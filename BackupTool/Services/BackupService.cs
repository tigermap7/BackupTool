using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using BackupTool.Models;

namespace BackupTool.Services
{
    /// <summary>
    /// 백업 진행 상황 정보
    /// </summary>
    public class BackupProgressInfo
    {
        public string Stage { get; set; } = string.Empty; // "복사", "압축", "완료"
        public string Message { get; set; } = string.Empty;
        public int ProgressPercentage { get; set; }
        public string CurrentFile { get; set; } = string.Empty;
    }

    /// <summary>
    /// 백업 작업을 처리하는 서비스
    /// </summary>
    public class BackupService
    {
        // Windows API: 절전 방지
        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern uint SetThreadExecutionState(uint esFlags);

        private const uint ES_CONTINUOUS = 0x80000000;
        private const uint ES_SYSTEM_REQUIRED = 0x00000001;
        private const uint ES_AWAYMODE_REQUIRED = 0x00000040;

        /// <summary>
        /// 진행 상황 보고를 위한 이벤트
        /// </summary>
        public event EventHandler<string>? ProgressChanged;

        /// <summary>
        /// 상세 진행 상황 보고를 위한 이벤트
        /// </summary>
        public event EventHandler<BackupProgressInfo>? DetailedProgressChanged;

        /// <summary>
        /// 백업에서 제외할 폴더/파일 패턴
        /// </summary>
        private readonly HashSet<string> _excludedFolders = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "node_modules",
            ".git",
            ".svn",
            "__pycache__",
            ".vs",
            ".vscode",
            "bin",
            "obj",
            ".idea",
            "target",
            "build",
            "dist",
            ".next",
            ".nuxt",
            "coverage",
            ".cache",
            "tmp",
            "temp"
        };

        private int _lastReportedPercentage = -1;
        private DateTime _lastProgressReport = DateTime.MinValue;
        private const int ProgressReportIntervalSeconds = 3; // 최소 3초마다 업데이트

        /// <summary>
        /// 제외할 폴더 목록을 설정합니다
        /// </summary>
        public void SetExcludedFolders(List<string> excludedFolders)
        {
            _excludedFolders.Clear();
            foreach (var folder in excludedFolders)
            {
                _excludedFolders.Add(folder);
            }
        }

        /// <summary>
        /// 임시 폴더를 정리합니다 (강제종료 시 복구용)
        /// </summary>
        public void CleanupTempFolders()
        {
            try
            {
                string tempBasePath = Path.GetTempPath();
                var directories = Directory.GetDirectories(tempBasePath);
                
                foreach (var dir in directories)
                {
                    // GUID 형식의 임시 폴더만 삭제 시도
                    string dirName = Path.GetFileName(dir);
                    if (Guid.TryParse(dirName, out _))
                    {
                        try
                        {
                            Directory.Delete(dir, true);
                        }
                        catch
                        {
                            // 다른 프로세스가 사용 중이면 무시
                        }
                    }
                }
            }
            catch
            {
                // 정리 실패는 무시
            }
        }

        /// <summary>
        /// 백업을 생성합니다
        /// </summary>
        /// <param name="sourceFolders">백업할 소스 폴더 목록</param>
        /// <param name="destinationFolder">백업 파일을 저장할 폴더</param>
        /// <param name="cancellationToken">취소 토큰</param>
        /// <returns>생성된 백업 파일의 전체 경로</returns>
        public async Task<string> CreateBackupAsync(List<string> sourceFolders, string destinationFolder, CancellationToken cancellationToken = default)
        {
            if (sourceFolders == null || sourceFolders.Count == 0)
                throw new ArgumentException("백업할 폴더를 하나 이상 선택해주세요.", nameof(sourceFolders));

            if (string.IsNullOrEmpty(destinationFolder))
                throw new ArgumentException("백업 대상 폴더를 선택해주세요.", nameof(destinationFolder));

            if (!Directory.Exists(destinationFolder))
                Directory.CreateDirectory(destinationFolder);

            // 백업 파일명 생성: backup_2026-02-11_143020.zip
            string timestamp = DateTime.Now.ToString("yyyy-MM-dd_HHmmss");
            string zipFileName = $"backup_{timestamp}.zip";
            string zipPath = Path.Combine(destinationFolder, zipFileName);

            ReportProgress($"백업 시작: {sourceFolders.Count}개 폴더");
            ReportProgress("💡 임시 폴더 없이 직접 ZIP으로 압축합니다 (디스크 공간 절약)");
            
            // 백업 중 시스템 절전 방지 (모니터가 꺼져도 백업 계속 진행)
            uint previousState = SetThreadExecutionState(ES_CONTINUOUS | ES_SYSTEM_REQUIRED | ES_AWAYMODE_REQUIRED);
            ReportProgress("🔋 백업 중 시스템 절전 방지 활성화");
            
            // 진행률 보고 초기화
            _lastReportedPercentage = -1;
            _lastProgressReport = DateTime.Now;

            try
            {
                // 1단계: 전체 파일 수 계산
                ReportDetailedProgress("준비", "파일 수 계산 중...", 0, "");
                int totalFiles = 0;
                foreach (var sourceFolder in sourceFolders)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    
                    if (Directory.Exists(sourceFolder))
                    {
                        totalFiles += await Task.Run(() => CountFiles(sourceFolder, cancellationToken), cancellationToken);
                    }
                }
                ReportProgress($"총 {totalFiles:N0}개 파일 발견");

                // 파일 수가 너무 많으면 경고
                if (totalFiles > 100000)
                {
                    ReportProgress($"⚠️ 경고: 파일 수가 매우 많습니다 ({totalFiles:N0}개). 백업에 오랜 시간이 걸릴 수 있습니다.");
                    ReportProgress("💡 팁: node_modules, .git, 캐시 폴더 등은 백업 대상에서 제외하는 것이 좋습니다.");
                }

                // 2단계: 직접 ZIP에 파일 추가
                ReportDetailedProgress("압축", "파일 압축 중...", 0, zipFileName);
                ReportProgress("ZIP 파일 생성 중...");
                
                int addedFiles = 0;
                await Task.Run(() =>
                {
                    using (FileStream zipStream = new FileStream(zipPath, FileMode.Create))
                    using (ZipArchive archive = new ZipArchive(zipStream, ZipArchiveMode.Create, false))
                    {
                        int folderIndex = 0;
                        foreach (var sourceFolder in sourceFolders)
                        {
                            cancellationToken.ThrowIfCancellationRequested();
                            
                            folderIndex++;
                            if (!Directory.Exists(sourceFolder))
                            {
                                ReportProgress($"경고: 폴더를 찾을 수 없습니다 - {sourceFolder}");
                                continue;
                            }

                            string folderName = Path.GetFileName(sourceFolder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
                            if (string.IsNullOrEmpty(folderName))
                                folderName = sourceFolder.Replace(":", "").Replace("\\", "_").Replace("/", "_");
                            
                            ReportProgress($"압축 중 ({folderIndex}/{sourceFolders.Count}): {folderName}");
                            
                            addedFiles = AddDirectoryToZip(archive, sourceFolder, folderName, totalFiles, addedFiles, cancellationToken);
                        }
                    }
                }, cancellationToken);
                
                ReportDetailedProgress("압축", "압축 완료", 100, zipFileName);

                // 파일 크기 확인
                FileInfo fileInfo = new FileInfo(zipPath);
                ReportProgress($"백업 완료: {FormatFileSize(fileInfo.Length)}");
                ReportDetailedProgress("완료", $"백업 완료: {FormatFileSize(fileInfo.Length)}", 100, zipFileName);

                return zipPath;
            }
            catch (OperationCanceledException)
            {
                // 취소됨 - 부분 완성된 ZIP 파일 삭제
                if (File.Exists(zipPath))
                {
                    try
                    {
                        File.Delete(zipPath);
                    }
                    catch { }
                }
                ReportProgress("백업이 취소되었습니다.");
                throw;
            }
            finally
            {
                // 시스템 절전 방지 해제
                SetThreadExecutionState(ES_CONTINUOUS);
                ReportProgress("🔋 시스템 절전 방지 해제");
            }
        }

        /// <summary>
        /// 폴더 내 전체 파일 수를 계산합니다 (제외 폴더 스킵)
        /// </summary>
        private int CountFiles(string directory, CancellationToken cancellationToken = default)
        {
            try
            {
                return CountFilesRecursive(new DirectoryInfo(directory), cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch
            {
                return 0;
            }
        }

        private int CountFilesRecursive(DirectoryInfo dir, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            
            if (!dir.Exists) return 0;

            // 제외 폴더인지 확인
            if (_excludedFolders.Contains(dir.Name))
            {
                return 0;
            }

            int count = 0;
            try
            {
                count += dir.GetFiles().Length;

                foreach (var subDir in dir.GetDirectories())
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    count += CountFilesRecursive(subDir, cancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch
            {
                // 액세스 거부 등의 오류 무시
            }

            return count;
        }

        /// <summary>
        /// 디렉토리를 ZIP 아카이브에 직접 추가합니다 (진행률 포함)
        /// </summary>
        private int AddDirectoryToZip(ZipArchive archive, string sourceDir, string entryPrefix, int totalFiles, int addedFiles, CancellationToken cancellationToken = default)
        {
            DirectoryInfo dir = new DirectoryInfo(sourceDir);
            
            if (!dir.Exists)
                return addedFiles;

            // 제외 폴더인지 확인
            if (_excludedFolders.Contains(dir.Name))
            {
                ReportProgress($"제외됨: {dir.Name}");
                return addedFiles;
            }

            // 파일 추가
            foreach (FileInfo file in dir.GetFiles())
            {
                cancellationToken.ThrowIfCancellationRequested();
                
                try
                {
                    string entryName = Path.Combine(entryPrefix, file.Name).Replace("\\", "/");
                    var entry = archive.CreateEntry(entryName, CompressionLevel.Optimal);
                    
                    using (var fileStream = file.OpenRead())
                    {
                        using (var entryStream = entry.Open())
                        {
                            // 취소 가능하도록 버퍼 단위로 복사 (대용량 파일은 진행률 보고)
                            CopyStreamWithCancellation(fileStream, entryStream, file.Length, file.Name, cancellationToken);
                            
                            // 스트림을 명시적으로 플러시하여 완전히 쓰기 완료
                            entryStream.Flush();
                        }
                        // entryStream이 완전히 닫힐 때까지 대기
                    }
                    
                    addedFiles++;
                    
                    int percentage = totalFiles > 0 ? (int)((addedFiles * 100.0) / totalFiles) : 0;
                    TimeSpan timeSinceLastReport = DateTime.Now - _lastProgressReport;
                    
                    // 업데이트 조건:
                    // 1. 처음 10개 파일
                    // 2. 퍼센트가 변경됨
                    // 3. 50개 파일마다
                    // 4. 마지막 보고 후 3초 경과 (대용량 파일 처리 중에도 업데이트)
                    if (addedFiles <= 10 || 
                        percentage != _lastReportedPercentage || 
                        addedFiles % 50 == 0 ||
                        timeSinceLastReport.TotalSeconds >= ProgressReportIntervalSeconds)
                    {
                        _lastReportedPercentage = percentage;
                        _lastProgressReport = DateTime.Now;
                        ReportDetailedProgress("압축", 
                            $"파일 압축 중... ({addedFiles:N0}/{totalFiles:N0})", 
                            percentage, 
                            file.Name);
                    }
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    ReportProgress($"경고: 파일 압축 실패 - {file.Name}: {ex.Message}");
                }
            }

            // 하위 디렉토리 추가
            foreach (DirectoryInfo subDir in dir.GetDirectories())
            {
                cancellationToken.ThrowIfCancellationRequested();
                
                try
                {
                    string subEntryPrefix = Path.Combine(entryPrefix, subDir.Name);
                    addedFiles = AddDirectoryToZip(archive, subDir.FullName, subEntryPrefix, totalFiles, addedFiles, cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    throw; // 취소는 상위로 전파
                }
                catch (Exception ex)
                {
                    ReportProgress($"경고: 폴더 압축 실패 - {subDir.Name}: {ex.Message}");
                }
            }

            return addedFiles;
        }

        /// <summary>
        /// [더 이상 사용 안 함] 디렉토리를 재귀적으로 복사합니다 (진행률 포함)
        /// </summary>
        private int CopyDirectoryWithProgress(string sourceDir, string destDir, int totalFiles, int copiedFiles, CancellationToken cancellationToken = default)
        {
            DirectoryInfo dir = new DirectoryInfo(sourceDir);
            
            if (!dir.Exists)
                throw new DirectoryNotFoundException($"소스 디렉토리를 찾을 수 없습니다: {sourceDir}");

            // 제외 폴더인지 확인
            if (_excludedFolders.Contains(dir.Name))
            {
                ReportProgress($"제외됨: {dir.Name}");
                return copiedFiles;
            }

            Directory.CreateDirectory(destDir);

            // 파일 복사
            foreach (FileInfo file in dir.GetFiles())
            {
                cancellationToken.ThrowIfCancellationRequested();
                
                try
                {
                    string targetFilePath = Path.Combine(destDir, file.Name);
                    
                    // 큰 파일은 취소 가능하도록 청크 단위로 복사
                    if (file.Length > 10 * 1024 * 1024) // 10MB 이상
                    {
                        CopyFileWithCancellation(file.FullName, targetFilePath, cancellationToken);
                    }
                    else
                    {
                        file.CopyTo(targetFilePath, true);
                    }
                    
                    copiedFiles++;
                    
                    int percentage = totalFiles > 0 ? (int)((copiedFiles * 100.0) / totalFiles) : 0;
                    
                    // 처음 10개는 항상 업데이트, 이후는 퍼센트 변경 또는 50개마다
                    if (copiedFiles <= 10 || percentage != _lastReportedPercentage || copiedFiles % 50 == 0)
                    {
                        _lastReportedPercentage = percentage;
                        ReportDetailedProgress("복사", 
                            $"파일 복사 중... ({copiedFiles:N0}/{totalFiles:N0})", 
                            percentage, 
                            file.Name);
                    }
                }
                catch (OperationCanceledException)
                {
                    throw; // 취소는 상위로 전파
                }
                catch (Exception ex)
                {
                    ReportProgress($"경고: 파일 복사 실패 - {file.Name}: {ex.Message}");
                }
            }

            // 하위 디렉토리 복사
            foreach (DirectoryInfo subDir in dir.GetDirectories())
            {
                cancellationToken.ThrowIfCancellationRequested();
                
                try
                {
                    string targetDirPath = Path.Combine(destDir, subDir.Name);
                    copiedFiles = CopyDirectoryWithProgress(subDir.FullName, targetDirPath, totalFiles, copiedFiles, cancellationToken);
                }
                catch (Exception ex)
                {
                    ReportProgress($"경고: 폴더 복사 실패 - {subDir.Name}: {ex.Message}");
                }
            }

            return copiedFiles;
        }

        /// <summary>
        /// 스트림을 취소 가능하도록 버퍼 단위로 복사합니다 (ZIP 압축용)
        /// </summary>
        private void CopyStreamWithCancellation(Stream source, Stream destination, long fileSize, string fileName, CancellationToken cancellationToken)
        {
            const int bufferSize = 81920; // 80KB 버퍼 (기본 CopyTo 버퍼 크기)
            const long largeFileThreshold = 50 * 1024 * 1024; // 50MB 이상을 대용량 파일로 간주
            byte[] buffer = new byte[bufferSize];
            
            long totalBytesRead = 0;
            int lastReportedPercent = -1;
            DateTime lastReport = DateTime.Now;
            bool isLargeFile = fileSize > largeFileThreshold;
            
            int bytesRead;
            while ((bytesRead = source.Read(buffer, 0, buffer.Length)) > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
                destination.Write(buffer, 0, bytesRead);
                
                totalBytesRead += bytesRead;
                
                // 대용량 파일의 경우 중간 진행률 보고
                if (isLargeFile && fileSize > 0)
                {
                    int currentPercent = (int)((totalBytesRead * 100) / fileSize);
                    TimeSpan timeSinceReport = DateTime.Now - lastReport;
                    
                    // 10% 단위로 또는 5초마다 보고
                    if ((currentPercent / 10 != lastReportedPercent / 10) || 
                        timeSinceReport.TotalSeconds >= 5)
                    {
                        lastReportedPercent = currentPercent;
                        lastReport = DateTime.Now;
                        string sizeInfo = $"{FormatFileSize(totalBytesRead)}/{FormatFileSize(fileSize)} ({currentPercent}%)";
                        ReportProgress($"⏳ 대용량 파일 처리 중: {fileName} - {sizeInfo}");
                    }
                }
            }
        }

        /// <summary>
        /// 큰 파일을 취소 가능하도록 청크 단위로 복사합니다
        /// </summary>
        private void CopyFileWithCancellation(string sourceFile, string destFile, CancellationToken cancellationToken)
        {
            const int bufferSize = 1024 * 1024; // 1MB 버퍼
            byte[] buffer = new byte[bufferSize];
            
            using (FileStream source = new FileStream(sourceFile, FileMode.Open, FileAccess.Read))
            using (FileStream dest = new FileStream(destFile, FileMode.Create, FileAccess.Write))
            {
                int bytesRead;
                while ((bytesRead = source.Read(buffer, 0, buffer.Length)) > 0)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    dest.Write(buffer, 0, bytesRead);
                }
            }
        }

        /// <summary>
        /// 파일 크기를 읽기 쉬운 형식으로 변환합니다
        /// </summary>
        private string FormatFileSize(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB", "TB" };
            double len = bytes;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }
            return $"{len:0.##} {sizes[order]}";
        }

        /// <summary>
        /// 진행 상황을 보고합니다
        /// </summary>
        private void ReportProgress(string message)
        {
            ProgressChanged?.Invoke(this, message);
        }

        /// <summary>
        /// 상세 진행 상황을 보고합니다
        /// </summary>
        private void ReportDetailedProgress(string stage, string message, int percentage, string currentFile)
        {
            DetailedProgressChanged?.Invoke(this, new BackupProgressInfo
            {
                Stage = stage,
                Message = message,
                ProgressPercentage = percentage,
                CurrentFile = currentFile
            });
        }
    }
}
