using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Drive.v3;
using Google.Apis.Services;
using Google.Apis.Upload;
using Newtonsoft.Json;

namespace BackupTool.Services
{
    /// <summary>
    /// Google Drive API를 사용하여 파일 업로드를 처리하는 서비스
    /// </summary>
    public class GoogleDriveService
    {
        private DriveService? _driveService;
        private readonly string _appDataPath;
        private readonly string _credentialsPath;
        private readonly string _tokenPath;

        /// <summary>
        /// 업로드 진행 상황 보고를 위한 이벤트
        /// </summary>
        public event EventHandler<string>? ProgressChanged;

        /// <summary>
        /// 업로드 진행률 보고를 위한 이벤트 (0-100)
        /// </summary>
        public event EventHandler<int>? UploadProgressChanged;

        public GoogleDriveService()
        {
            _appDataPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "BackupTool");
            
            _credentialsPath = Path.Combine(_appDataPath, "google_credentials.json");
            _tokenPath = Path.Combine(_appDataPath, "token.json");

            Directory.CreateDirectory(_appDataPath);
        }

        /// <summary>
        /// Google API 인증 정보를 저장합니다
        /// </summary>
        /// <param name="clientId">Google API Client ID</param>
        /// <param name="clientSecret">Google API Client Secret</param>
        public void SaveCredentials(string clientId, string clientSecret)
        {
            if (string.IsNullOrWhiteSpace(clientId))
                throw new ArgumentException("Client ID를 입력해주세요.", nameof(clientId));

            if (string.IsNullOrWhiteSpace(clientSecret))
                throw new ArgumentException("Client Secret을 입력해주세요.", nameof(clientSecret));

            var credentials = new
            {
                installed = new
                {
                    client_id = clientId,
                    client_secret = clientSecret,
                    auth_uri = "https://accounts.google.com/o/oauth2/auth",
                    token_uri = "https://oauth2.googleapis.com/token",
                    auth_provider_x509_cert_url = "https://www.googleapis.com/oauth2/v1/certs",
                    redirect_uris = new[] { "http://localhost" }
                }
            };

            File.WriteAllText(_credentialsPath, JsonConvert.SerializeObject(credentials, Formatting.Indented));
            ReportProgress("Google API 인증 정보가 저장되었습니다.");
        }

        /// <summary>
        /// 인증 정보가 저장되어 있는지 확인합니다
        /// </summary>
        public bool HasCredentials()
        {
            return File.Exists(_credentialsPath);
        }

        /// <summary>
        /// 이미 인증이 완료되었는지 확인합니다
        /// </summary>
        public bool IsAuthenticated()
        {
            return _driveService != null && File.Exists(_tokenPath);
        }

        /// <summary>
        /// Google OAuth2 인증을 수행합니다
        /// </summary>
        public async Task AuthenticateAsync()
        {
            if (!File.Exists(_credentialsPath))
                throw new FileNotFoundException("Google API 인증 정보를 먼저 설정해주세요.");

            ReportProgress("Google 인증 중...");

            try
            {
                using (var stream = new FileStream(_credentialsPath, FileMode.Open, FileAccess.Read))
                {
                    UserCredential credential = await GoogleWebAuthorizationBroker.AuthorizeAsync(
                        GoogleClientSecrets.FromStream(stream).Secrets,
                        new[] { DriveService.Scope.DriveFile },
                        "user",
                        CancellationToken.None,
                        new Google.Apis.Util.Store.FileDataStore(_appDataPath, true));

                    _driveService = new DriveService(new BaseClientService.Initializer()
                    {
                        HttpClientInitializer = credential,
                        ApplicationName = "BackupTool"
                    });
                }

                ReportProgress("Google 인증이 완료되었습니다.");
            }
            catch (Exception ex)
            {
                ReportProgress($"인증 실패: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// 파일을 Google Drive에 업로드합니다
        /// </summary>
        /// <param name="filePath">업로드할 파일 경로</param>
        /// <returns>업로드된 파일의 Google Drive ID</returns>
        public async Task<string> UploadFileAsync(string filePath)
        {
            if (_driveService == null)
                throw new InvalidOperationException("Google 인증을 먼저 수행해주세요.");

            if (!File.Exists(filePath))
                throw new FileNotFoundException("업로드할 파일을 찾을 수 없습니다.", filePath);

            ReportProgress("Google Drive 업로드 중...");

            var fileMetadata = new Google.Apis.Drive.v3.Data.File()
            {
                Name = Path.GetFileName(filePath),
                MimeType = "application/zip"
            };

            try
            {
                using (var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read))
                {
                    var request = _driveService.Files.Create(fileMetadata, stream, "application/zip");
                    request.Fields = "id, name, size";

                    // 업로드 진행률 보고
                    request.ProgressChanged += (progress) =>
                    {
                        switch (progress.Status)
                        {
                            case UploadStatus.Uploading:
                                long bytesSent = progress.BytesSent;
                                long totalBytes = stream.Length;
                                int percentage = (int)((bytesSent * 100) / totalBytes);
                                ReportProgress($"업로드 중: {percentage}% ({FormatFileSize(bytesSent)} / {FormatFileSize(totalBytes)})");
                                ReportUploadProgress(percentage);
                                break;
                            case UploadStatus.Completed:
                                ReportProgress("업로드 완료");
                                ReportUploadProgress(100);
                                break;
                            case UploadStatus.Failed:
                                ReportProgress("업로드 실패");
                                break;
                        }
                    };

                    var uploadResult = await request.UploadAsync();

                    if (uploadResult.Status != UploadStatus.Completed)
                        throw new Exception($"업로드 실패: {uploadResult.Exception?.Message}");

                    var file = request.ResponseBody;
                    ReportProgress($"Google Drive 업로드 완료: {file.Name} (ID: {file.Id})");
                    
                    return file.Id;
                }
            }
            catch (Exception ex)
            {
                ReportProgress($"업로드 실패: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// 저장된 인증 정보를 삭제합니다
        /// </summary>
        public void ClearAuthentication()
        {
            if (File.Exists(_tokenPath))
            {
                try
                {
                    File.Delete(_tokenPath);
                    ReportProgress("인증 정보가 삭제되었습니다.");
                }
                catch (Exception ex)
                {
                    ReportProgress($"인증 정보 삭제 실패: {ex.Message}");
                }
            }

            _driveService = null;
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
        /// 업로드 진행률을 보고합니다
        /// </summary>
        private void ReportUploadProgress(int percentage)
        {
            UploadProgressChanged?.Invoke(this, percentage);
        }
    }
}
