using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace BackupTool.Services
{
    /// <summary>
    /// 백업 내용의 해시를 계산하고 비교하는 서비스
    /// </summary>
    public class BackupHashService
    {
        private readonly string _hashFilePath;

        public BackupHashService()
        {
            string appDataPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "BackupTool");
            Directory.CreateDirectory(appDataPath);
            _hashFilePath = Path.Combine(appDataPath, "last_backup_hash.json");
        }

        /// <summary>
        /// 폴더들의 전체 해시를 계산합니다
        /// </summary>
        public async Task<string> CalculateFoldersHashAsync(List<string> folders)
        {
            var folderHashes = new List<string>();

            foreach (var folder in folders.OrderBy(f => f))
            {
                if (Directory.Exists(folder))
                {
                    string folderHash = await CalculateFolderHashAsync(folder);
                    folderHashes.Add($"{folder}:{folderHash}");
                }
            }

            // 모든 폴더 해시를 결합하여 전체 해시 생성
            string combined = string.Join("|", folderHashes);
            return ComputeHash(combined);
        }

        /// <summary>
        /// 단일 폴더의 해시를 계산합니다 (파일 목록, 크기, 수정일 기반)
        /// </summary>
        private async Task<string> CalculateFolderHashAsync(string folderPath)
        {
            return await Task.Run(() =>
            {
                var fileInfos = new List<string>();

                try
                {
                    var files = Directory.GetFiles(folderPath, "*", SearchOption.AllDirectories)
                                        .OrderBy(f => f);

                    foreach (var file in files)
                    {
                        try
                        {
                            FileInfo fi = new FileInfo(file);
                            // 상대 경로, 파일 크기, 수정 시간을 조합
                            string relativePath = file.Substring(folderPath.Length);
                            string fileInfo = $"{relativePath}|{fi.Length}|{fi.LastWriteTimeUtc.Ticks}";
                            fileInfos.Add(fileInfo);
                        }
                        catch
                        {
                            // 접근할 수 없는 파일은 무시
                            continue;
                        }
                    }
                }
                catch
                {
                    // 폴더 접근 오류는 무시
                }

                string combined = string.Join("\n", fileInfos);
                return ComputeHash(combined);
            });
        }

        /// <summary>
        /// 문자열의 SHA256 해시를 계산합니다
        /// </summary>
        private string ComputeHash(string input)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = Encoding.UTF8.GetBytes(input);
                byte[] hash = sha256.ComputeHash(bytes);
                return Convert.ToBase64String(hash);
            }
        }

        /// <summary>
        /// 마지막 백업 해시를 저장합니다
        /// </summary>
        public void SaveLastBackupHash(string hash, List<string> folders)
        {
            var data = new
            {
                Hash = hash,
                Folders = folders,
                Timestamp = DateTime.Now
            };

            string json = JsonConvert.SerializeObject(data, Formatting.Indented);
            File.WriteAllText(_hashFilePath, json);
        }

        /// <summary>
        /// 마지막 백업 해시를 로드합니다
        /// </summary>
        public (string? hash, List<string>? folders, DateTime? timestamp) LoadLastBackupHash()
        {
            try
            {
                if (File.Exists(_hashFilePath))
                {
                    string json = File.ReadAllText(_hashFilePath);
                    dynamic? data = JsonConvert.DeserializeObject(json);
                    
                    if (data != null)
                    {
                        return (
                            data.Hash?.ToString(),
                            (data.Folders as Newtonsoft.Json.Linq.JArray)?.ToObject<List<string>>(),
                            data.Timestamp != null ? (DateTime)data.Timestamp : null
                        );
                    }
                }
            }
            catch
            {
                // 파일 로드 실패는 무시
            }

            return (null, null, null);
        }

        /// <summary>
        /// 현재 폴더들이 이전 백업과 동일한지 확인합니다
        /// </summary>
        public async Task<(bool isDuplicate, DateTime? lastBackupTime)> IsDuplicateBackupAsync(List<string> folders)
        {
            // 이전 백업 정보 로드
            var (lastHash, lastFolders, lastTimestamp) = LoadLastBackupHash();

            if (string.IsNullOrEmpty(lastHash) || lastFolders == null)
            {
                return (false, null); // 이전 백업 없음
            }

            // 폴더 목록이 다르면 중복 아님
            var currentFoldersSet = new HashSet<string>(folders.Select(f => f.ToLower()));
            var lastFoldersSet = new HashSet<string>(lastFolders.Select(f => f.ToLower()));
            
            if (!currentFoldersSet.SetEquals(lastFoldersSet))
            {
                return (false, lastTimestamp);
            }

            // 현재 폴더들의 해시 계산
            string currentHash = await CalculateFoldersHashAsync(folders);

            // 해시 비교
            bool isDuplicate = currentHash == lastHash;
            return (isDuplicate, lastTimestamp);
        }

        /// <summary>
        /// 마지막 백업 해시 정보를 삭제합니다
        /// </summary>
        public void ClearLastBackupHash()
        {
            if (File.Exists(_hashFilePath))
            {
                try
                {
                    File.Delete(_hashFilePath);
                }
                catch
                {
                    // 삭제 실패는 무시
                }
            }
        }
    }
}
