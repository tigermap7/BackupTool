using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using BackupTool.Models;
using BackupTool.Services;
using MessageBox = System.Windows.MessageBox;
using MessageBoxButton = System.Windows.MessageBoxButton;
using MessageBoxImage = System.Windows.MessageBoxImage;
using Application = System.Windows.Application;

namespace BackupTool.ViewModels
{
    /// <summary>
    /// 메인 윈도우의 ViewModel
    /// </summary>
    public class MainViewModel : INotifyPropertyChanged
    {
        private readonly BackupService _backupService;
        private readonly GoogleDriveService _driveService;
        private readonly SchedulerService _schedulerService;
        private readonly ConfigurationService _configService;
        private readonly BackupHashService _hashService;

        // Properties
        private ObservableCollection<string> _sourceFolders = new ObservableCollection<string>();
        private string _destinationFolder = string.Empty;
        private ObservableCollection<string> _logMessages = new ObservableCollection<string>();
        private bool _enableGoogleDrive;
        private string _googleClientId = string.Empty;
        private string _googleClientSecret = string.Empty;
        private bool _isGoogleAuthenticated;
        private string _googleAuthStatus = "인증되지 않음";
        private bool _enableAutoBackup;
        private string _selectedFrequency = "Daily";
        private TimeSpan _backupTime = new TimeSpan(2, 0, 0);
        private int _selectedDayOfWeek;
        private int _selectedDayOfMonth = 1;
        private bool _isBackupRunning;
        private string? _selectedFolder;
        private DateTime? _nextBackupTime;
        private bool _isDarkMode = true;
        private int _progressPercentage;
        private string _progressMessage = string.Empty;
        private string _currentStage = string.Empty;
        private string _currentFile = string.Empty;
        private ObservableCollection<string> _excludedFolders = new ObservableCollection<string>();
        private string? _selectedExcludedFolder;
        private string _newExcludedFolder = string.Empty;
        private CancellationTokenSource? _backupCancellationTokenSource;

        public event PropertyChangedEventHandler? PropertyChanged;

        // Observable Properties
        public ObservableCollection<string> SourceFolders
        {
            get => _sourceFolders;
            set { _sourceFolders = value; OnPropertyChanged(); }
        }

        public string DestinationFolder
        {
            get => _destinationFolder;
            set { _destinationFolder = value; OnPropertyChanged(); }
        }

        public ObservableCollection<string> LogMessages
        {
            get => _logMessages;
            set { _logMessages = value; OnPropertyChanged(); }
        }

        public bool EnableGoogleDrive
        {
            get => _enableGoogleDrive;
            set { _enableGoogleDrive = value; OnPropertyChanged(); }
        }

        public string GoogleClientId
        {
            get => _googleClientId;
            set { _googleClientId = value; OnPropertyChanged(); }
        }

        public string GoogleClientSecret
        {
            get => _googleClientSecret;
            set { _googleClientSecret = value; OnPropertyChanged(); }
        }

        public bool IsGoogleAuthenticated
        {
            get => _isGoogleAuthenticated;
            set { _isGoogleAuthenticated = value; OnPropertyChanged(); }
        }

        public string GoogleAuthStatus
        {
            get => _googleAuthStatus;
            set { _googleAuthStatus = value; OnPropertyChanged(); }
        }

        public bool EnableAutoBackup
        {
            get => _enableAutoBackup;
            set
            {
                _enableAutoBackup = value;
                OnPropertyChanged();
                if (value)
                    UpdateScheduler();
                else
                    _schedulerService.StopScheduler();
            }
        }

        public string SelectedFrequency
        {
            get => _selectedFrequency;
            set { _selectedFrequency = value; OnPropertyChanged(); }
        }

        public TimeSpan BackupTime
        {
            get => _backupTime;
            set 
            { 
                _backupTime = value; 
                OnPropertyChanged();
                OnPropertyChanged(nameof(BackupHour));
                OnPropertyChanged(nameof(BackupMinute));
            }
        }

        public int BackupHour
        {
            get => _backupTime.Hours;
            set
            {
                _backupTime = new TimeSpan(value, _backupTime.Minutes, 0);
                OnPropertyChanged();
                OnPropertyChanged(nameof(BackupTime));
            }
        }

        public int BackupMinute
        {
            get => _backupTime.Minutes;
            set
            {
                _backupTime = new TimeSpan(_backupTime.Hours, value, 0);
                OnPropertyChanged();
                OnPropertyChanged(nameof(BackupTime));
            }
        }

        public int SelectedDayOfWeek
        {
            get => _selectedDayOfWeek;
            set { _selectedDayOfWeek = value; OnPropertyChanged(); }
        }

        public int SelectedDayOfMonth
        {
            get => _selectedDayOfMonth;
            set { _selectedDayOfMonth = value; OnPropertyChanged(); }
        }

        public bool IsBackupRunning
        {
            get => _isBackupRunning;
            set { _isBackupRunning = value; OnPropertyChanged(); }
        }

        public string? SelectedFolder
        {
            get => _selectedFolder;
            set { _selectedFolder = value; OnPropertyChanged(); }
        }

        public DateTime? NextBackupTime
        {
            get => _nextBackupTime;
            set { _nextBackupTime = value; OnPropertyChanged(); OnPropertyChanged(nameof(NextBackupTimeText)); }
        }

        public string NextBackupTimeText => NextBackupTime.HasValue 
            ? $"다음 백업: {NextBackupTime.Value:yyyy-MM-dd HH:mm:ss}" 
            : "예약된 백업 없음";

        public bool IsDarkMode
        {
            get => _isDarkMode;
            set
            {
                _isDarkMode = value;
                OnPropertyChanged();
                ApplyTheme(value ? "Dark" : "Light");
            }
        }

        public int ProgressPercentage
        {
            get => _progressPercentage;
            set { _progressPercentage = value; OnPropertyChanged(); }
        }

        public string ProgressMessage
        {
            get => _progressMessage;
            set { _progressMessage = value; OnPropertyChanged(); }
        }

        public string CurrentStage
        {
            get => _currentStage;
            set { _currentStage = value; OnPropertyChanged(); }
        }

        public string CurrentFile
        {
            get => _currentFile;
            set { _currentFile = value; OnPropertyChanged(); }
        }

        public ObservableCollection<string> ExcludedFolders
        {
            get => _excludedFolders;
            set { _excludedFolders = value; OnPropertyChanged(); }
        }

        public string? SelectedExcludedFolder
        {
            get => _selectedExcludedFolder;
            set { _selectedExcludedFolder = value; OnPropertyChanged(); }
        }

        public string NewExcludedFolder
        {
            get => _newExcludedFolder;
            set { _newExcludedFolder = value; OnPropertyChanged(); }
        }

        public ObservableCollection<string> Frequencies { get; } = new ObservableCollection<string>
        {
            "Daily", "Weekly", "Monthly"
        };

        // Commands
        public ICommand AddFolderCommand { get; }
        public ICommand RemoveFolderCommand { get; }
        public ICommand BrowseDestinationCommand { get; }
        public ICommand BackupNowCommand { get; }
        public ICommand CancelBackupCommand { get; }
        public ICommand SaveGoogleCredentialsCommand { get; }
        public ICommand AuthenticateGoogleCommand { get; }
        public ICommand SaveSettingsCommand { get; }
        public ICommand ToggleThemeCommand { get; }
        public ICommand AddExcludedFolderCommand { get; }
        public ICommand RemoveExcludedFolderCommand { get; }

        public MainViewModel()
        {
            _backupService = new BackupService();
            _driveService = new GoogleDriveService();
            _schedulerService = new SchedulerService();
            _configService = new ConfigurationService();
            _hashService = new BackupHashService();

            // 이벤트 핸들러 등록
            _backupService.ProgressChanged += OnBackupProgress;
            _backupService.DetailedProgressChanged += OnDetailedBackupProgress;
            _driveService.ProgressChanged += OnDriveProgress;
            _driveService.UploadProgressChanged += OnUploadProgress;
            _schedulerService.StatusChanged += OnSchedulerStatus;
            _schedulerService.NextRunTimeChanged += OnNextRunTimeChanged;

            // Commands 초기화
            AddFolderCommand = new RelayCommand(_ => AddFolder());
            RemoveFolderCommand = new RelayCommand(_ => RemoveFolder(), _ => SelectedFolder != null);
            BrowseDestinationCommand = new RelayCommand(_ => BrowseDestination());
            BackupNowCommand = new AsyncRelayCommand(async _ => await ExecuteBackupAsync(), _ => !IsBackupRunning);
            CancelBackupCommand = new RelayCommand(_ => CancelBackup(), _ => IsBackupRunning);
            SaveGoogleCredentialsCommand = new RelayCommand(_ => SaveGoogleCredentials());
            AuthenticateGoogleCommand = new AsyncRelayCommand(async _ => await AuthenticateGoogleAsync());
            SaveSettingsCommand = new RelayCommand(_ => SaveSettings());
            ToggleThemeCommand = new RelayCommand(_ => IsDarkMode = !IsDarkMode);
            AddExcludedFolderCommand = new RelayCommand(_ => AddExcludedFolder(), _ => !string.IsNullOrWhiteSpace(NewExcludedFolder));
            RemoveExcludedFolderCommand = new RelayCommand(_ => RemoveExcludedFolder(), _ => SelectedExcludedFolder != null);

            // 강제종료 시 남은 임시 폴더 정리
            _backupService.CleanupTempFolders();

            // 설정 로드
            LoadSettings();

            // Google 인증 상태 확인
            CheckGoogleAuthStatus();
        }

        private void AddFolder()
        {
            var dialog = new System.Windows.Forms.FolderBrowserDialog
            {
                Description = "백업할 폴더를 선택하세요",
                ShowNewFolderButton = false
            };

            if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                if (!SourceFolders.Contains(dialog.SelectedPath))
                {
                    SourceFolders.Add(dialog.SelectedPath);
                    AddLog($"폴더 추가: {dialog.SelectedPath}");
                    AutoSaveSettings(); // 자동 저장
                }
                else
                {
                    MessageBox.Show("이미 추가된 폴더입니다.", "알림", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
        }

        private void RemoveFolder()
        {
            if (SelectedFolder != null && SourceFolders.Contains(SelectedFolder))
            {
                AddLog($"폴더 제거: {SelectedFolder}");
                SourceFolders.Remove(SelectedFolder);
                AutoSaveSettings(); // 자동 저장
            }
        }

        private void BrowseDestination()
        {
            var dialog = new System.Windows.Forms.FolderBrowserDialog
            {
                Description = "백업 파일을 저장할 폴더를 선택하세요",
                ShowNewFolderButton = true
            };

            if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                DestinationFolder = dialog.SelectedPath;
                AddLog($"대상 폴더 설정: {dialog.SelectedPath}");
                AutoSaveSettings(); // 자동 저장
            }
        }

        private void AddExcludedFolder()
        {
            if (string.IsNullOrWhiteSpace(NewExcludedFolder))
                return;

            if (!ExcludedFolders.Contains(NewExcludedFolder))
            {
                ExcludedFolders.Add(NewExcludedFolder);
                AddLog($"제외 폴더 추가: {NewExcludedFolder}");
                NewExcludedFolder = string.Empty;
                AutoSaveSettings();
            }
            else
            {
                MessageBox.Show("이미 추가된 패턴입니다.", "알림", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void RemoveExcludedFolder()
        {
            if (SelectedExcludedFolder != null && ExcludedFolders.Contains(SelectedExcludedFolder))
            {
                AddLog($"제외 폴더 제거: {SelectedExcludedFolder}");
                ExcludedFolders.Remove(SelectedExcludedFolder);
                AutoSaveSettings();
            }
        }

        private async Task ExecuteBackupAsync()
        {
            if (SourceFolders.Count == 0)
            {
                MessageBox.Show("백업할 폴더를 하나 이상 추가해주세요.", "알림", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrEmpty(DestinationFolder))
            {
                MessageBox.Show("백업 파일을 저장할 폴더를 선택해주세요.", "알림", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            IsBackupRunning = true;
            _backupCancellationTokenSource = new CancellationTokenSource();
            AddLog("=== 백업 시작 ===");

            try
            {
                // 중복 백업 체크
                AddLog("백업 내용 확인 중...");
                var (isDuplicate, lastBackupTime) = await _hashService.IsDuplicateBackupAsync(SourceFolders.ToList());

                if (isDuplicate && lastBackupTime.HasValue)
                {
                    AddLog($"이전 백업과 동일한 내용입니다. (마지막 백업: {lastBackupTime.Value:yyyy-MM-dd HH:mm:ss})");
                    
                    var result = MessageBox.Show(
                        $"백업할 폴더의 내용이 이전 백업과 동일합니다.\n\n" +
                        $"마지막 백업 시간: {lastBackupTime.Value:yyyy-MM-dd HH:mm:ss}\n\n" +
                        $"그래도 백업을 진행하시겠습니까?",
                        "중복 백업 확인",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Question);

                    if (result == System.Windows.MessageBoxResult.No)
                    {
                        AddLog("백업이 취소되었습니다.");
                        MessageBox.Show("백업이 취소되었습니다.", "취소됨", MessageBoxButton.OK, MessageBoxImage.Information);
                        return;
                    }

                    AddLog("사용자 요청으로 중복 백업을 진행합니다.");
                }
                else
                {
                    AddLog("새로운 변경사항이 감지되었습니다.");
                }

                // ZIP 생성 (제외 폴더 포함)
                _backupService.SetExcludedFolders(ExcludedFolders.ToList());
                string zipPath = await _backupService.CreateBackupAsync(
                    SourceFolders.ToList(),
                    DestinationFolder,
                    _backupCancellationTokenSource.Token);

                AddLog($"백업 파일 생성 완료: {zipPath}");

                // 백업 성공 시 해시 저장
                string currentHash = await _hashService.CalculateFoldersHashAsync(SourceFolders.ToList());
                _hashService.SaveLastBackupHash(currentHash, SourceFolders.ToList());
                AddLog("백업 정보가 저장되었습니다.");

                // Google Drive 업로드
                if (EnableGoogleDrive && IsGoogleAuthenticated)
                {
                    try
                    {
                        string fileId = await _driveService.UploadFileAsync(zipPath);
                        AddLog($"Google Drive 업로드 완료 (File ID: {fileId})");
                    }
                    catch (Exception ex)
                    {
                        AddLog($"Google Drive 업로드 실패: {ex.Message}");
                        MessageBox.Show($"Google Drive 업로드 중 오류가 발생했습니다:\n{ex.Message}", 
                            "오류", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }

                AddLog("=== 백업 완료 ===");
                MessageBox.Show("백업이 완료되었습니다!", "완료", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (OperationCanceledException)
            {
                AddLog("=== 백업 취소됨 ===");
                MessageBox.Show("백업이 취소되었습니다.", "취소됨", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                AddLog($"백업 실패: {ex.Message}");
                MessageBox.Show($"백업 중 오류가 발생했습니다:\n{ex.Message}", 
                    "오류", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsBackupRunning = false;
                ProgressPercentage = 0;
                ProgressMessage = string.Empty;
                CurrentStage = string.Empty;
                CurrentFile = string.Empty;
                _backupCancellationTokenSource?.Dispose();
                _backupCancellationTokenSource = null;
            }
        }

        private void CancelBackup()
        {
            if (_backupCancellationTokenSource != null && !_backupCancellationTokenSource.Token.IsCancellationRequested)
            {
                AddLog("백업 취소 요청 - 현재 파일 처리가 완료되는 대로 중지됩니다...");
                CurrentStage = "취소 중";
                ProgressMessage = "백업 취소 중... 현재 파일 처리 후 중지됩니다.";
                CurrentFile = "취소 처리 중...";
                
                _backupCancellationTokenSource.Cancel();
                
                // 취소 처리 모니터링 (별도 작업으로 실행)
                Task.Run(async () =>
                {
                    await Task.Delay(5000); // 5초 대기
                    
                    if (IsBackupRunning)
                    {
                        Application.Current.Dispatcher.Invoke(() =>
                        {
                            AddLog("⚠️ 취소 처리 중입니다. 큰 파일을 처리 중이면 시간이 걸릴 수 있습니다.");
                        });
                    }
                    
                    await Task.Delay(10000); // 추가 10초 대기
                    
                    if (IsBackupRunning)
                    {
                        Application.Current.Dispatcher.Invoke(() =>
                        {
                            AddLog("⚠️ 취소 처리가 예상보다 오래 걸리고 있습니다. 계속 대기 중...");
                        });
                    }
                });
            }
        }

        private void SaveGoogleCredentials()
        {
            if (string.IsNullOrWhiteSpace(GoogleClientId) || string.IsNullOrWhiteSpace(GoogleClientSecret))
            {
                MessageBox.Show("Client ID와 Client Secret을 모두 입력해주세요.", 
                    "알림", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                _driveService.SaveCredentials(GoogleClientId, GoogleClientSecret);
                AddLog("Google API 인증 정보가 저장되었습니다.");
                MessageBox.Show("Google API 인증 정보가 저장되었습니다.\n이제 '인증' 버튼을 클릭하여 인증을 진행해주세요.", 
                    "완료", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                AddLog($"인증 정보 저장 실패: {ex.Message}");
                MessageBox.Show($"인증 정보 저장 중 오류가 발생했습니다:\n{ex.Message}", 
                    "오류", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task AuthenticateGoogleAsync()
        {
            if (!_driveService.HasCredentials())
            {
                MessageBox.Show("먼저 Google API 인증 정보를 저장해주세요.", 
                    "알림", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                await _driveService.AuthenticateAsync();
                IsGoogleAuthenticated = true;
                GoogleAuthStatus = "인증 완료";
                AddLog("Google Drive 인증이 완료되었습니다.");
                MessageBox.Show("Google Drive 인증이 완료되었습니다!", 
                    "완료", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                IsGoogleAuthenticated = false;
                GoogleAuthStatus = "인증 실패";
                AddLog($"Google 인증 실패: {ex.Message}");
                MessageBox.Show($"Google 인증 중 오류가 발생했습니다:\n{ex.Message}", 
                    "오류", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CheckGoogleAuthStatus()
        {
            if (_driveService.HasCredentials() && _driveService.IsAuthenticated())
            {
                IsGoogleAuthenticated = true;
                GoogleAuthStatus = "인증 완료";
            }
            else
            {
                IsGoogleAuthenticated = false;
                GoogleAuthStatus = "인증되지 않음";
            }
        }

        private void SaveSettings()
        {
            var config = new BackupConfiguration
            {
                SourceFolders = SourceFolders.ToList(),
                DestinationFolder = DestinationFolder,
                EnableGoogleDrive = EnableGoogleDrive,
                GoogleClientId = GoogleClientId,
                GoogleClientSecret = GoogleClientSecret,
                EnableAutoBackup = EnableAutoBackup,
                BackupFrequency = SelectedFrequency,
                BackupTime = BackupTime,
                DayOfWeek = SelectedDayOfWeek,
                DayOfMonth = SelectedDayOfMonth,
                Theme = IsDarkMode ? "Dark" : "Light",
                ExcludedFolders = ExcludedFolders.ToList()
            };

            try
            {
                _configService.SaveConfiguration(config);
                AddLog("설정이 저장되었습니다.");
                MessageBox.Show("설정이 저장되었습니다!", "완료", MessageBoxButton.OK, MessageBoxImage.Information);

                // 스케줄러 업데이트
                if (EnableAutoBackup)
                    UpdateScheduler();
            }
            catch (Exception ex)
            {
                AddLog($"설정 저장 실패: {ex.Message}");
                MessageBox.Show($"설정 저장 중 오류가 발생했습니다:\n{ex.Message}", 
                    "오류", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // 자동 저장 (메시지 박스 없이)
        public void AutoSaveSettings()
        {
            var config = new BackupConfiguration
            {
                SourceFolders = SourceFolders.ToList(),
                DestinationFolder = DestinationFolder,
                EnableGoogleDrive = EnableGoogleDrive,
                GoogleClientId = GoogleClientId,
                GoogleClientSecret = GoogleClientSecret,
                EnableAutoBackup = EnableAutoBackup,
                BackupFrequency = SelectedFrequency,
                BackupTime = BackupTime,
                DayOfWeek = SelectedDayOfWeek,
                DayOfMonth = SelectedDayOfMonth,
                Theme = IsDarkMode ? "Dark" : "Light",
                ExcludedFolders = ExcludedFolders.ToList()
            };

            try
            {
                _configService.SaveConfiguration(config);
                AddLog("설정이 자동 저장되었습니다.");
            }
            catch (Exception ex)
            {
                AddLog($"자동 저장 실패: {ex.Message}");
            }
        }

        private void LoadSettings()
        {
            try
            {
                var config = _configService.LoadConfiguration();

                SourceFolders = new ObservableCollection<string>(config.SourceFolders);
                DestinationFolder = config.DestinationFolder;
                EnableGoogleDrive = config.EnableGoogleDrive;
                GoogleClientId = config.GoogleClientId;
                GoogleClientSecret = config.GoogleClientSecret;
                EnableAutoBackup = config.EnableAutoBackup;
                SelectedFrequency = config.BackupFrequency;
                BackupTime = config.BackupTime;
                SelectedDayOfWeek = config.DayOfWeek;
                SelectedDayOfMonth = config.DayOfMonth;
                IsDarkMode = config.Theme == "Dark";
                ExcludedFolders = new ObservableCollection<string>(config.ExcludedFolders);

                if (_configService.ConfigurationExists())
                    AddLog("설정이 로드되었습니다.");
                else
                    AddLog("BackupTool에 오신 것을 환영합니다!");

                // 스케줄러 시작
                if (EnableAutoBackup)
                    UpdateScheduler();
            }
            catch (Exception ex)
            {
                AddLog($"설정 로드 실패: {ex.Message}");
            }
        }

        private void UpdateScheduler()
        {
            var config = new BackupConfiguration
            {
                EnableAutoBackup = EnableAutoBackup,
                BackupFrequency = SelectedFrequency,
                BackupTime = BackupTime,
                DayOfWeek = SelectedDayOfWeek,
                DayOfMonth = SelectedDayOfMonth
            };

            _schedulerService.StartScheduler(config, async () =>
            {
                await Application.Current.Dispatcher.InvokeAsync(async () =>
                {
                    await ExecuteBackupAsync();
                });
            });
        }

        private void OnBackupProgress(object? sender, string message)
        {
            Application.Current.Dispatcher.Invoke(() => AddLog(message));
        }

        private void OnDetailedBackupProgress(object? sender, BackupProgressInfo info)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                CurrentStage = info.Stage;
                ProgressMessage = info.Message;
                ProgressPercentage = info.ProgressPercentage;
                CurrentFile = info.CurrentFile;
            });
        }

        private void OnDriveProgress(object? sender, string message)
        {
            Application.Current.Dispatcher.Invoke(() => AddLog(message));
        }

        private void OnUploadProgress(object? sender, int percentage)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                CurrentStage = "업로드";
                ProgressPercentage = percentage;
                ProgressMessage = $"Google Drive 업로드 중... ({percentage}%)";
            });
        }

        private void OnSchedulerStatus(object? sender, string message)
        {
            Application.Current.Dispatcher.Invoke(() => AddLog(message));
        }

        private void OnNextRunTimeChanged(object? sender, DateTime nextRunTime)
        {
            Application.Current.Dispatcher.Invoke(() => NextBackupTime = nextRunTime);
        }

        private void AddLog(string message)
        {
            string timestamp = DateTime.Now.ToString("HH:mm:ss");
            LogMessages.Add($"[{timestamp}] {message}");

            // 로그가 너무 많아지면 오래된 것 삭제
            while (LogMessages.Count > 500)
            {
                LogMessages.RemoveAt(0);
            }
        }

        private void ApplyTheme(string themeName)
        {
            var app = Application.Current;
            if (app == null) return;

            var newTheme = new ResourceDictionary
            {
                Source = new Uri($"Themes/{themeName}Theme.xaml", UriKind.Relative)
            };

            // 기존 테마 제거
            var oldTheme = app.Resources.MergedDictionaries
                .FirstOrDefault(d => d.Source?.OriginalString?.Contains("Theme.xaml") == true);
            
            if (oldTheme != null)
            {
                app.Resources.MergedDictionaries.Remove(oldTheme);
            }

            // 새 테마 추가
            app.Resources.MergedDictionaries.Add(newTheme);
            
            AddLog($"테마 변경: {themeName} 모드");
        }

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
