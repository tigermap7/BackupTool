using System;
using System.Collections.Generic;

namespace BackupTool.Models
{
    /// <summary>
    /// 백업 설정 정보를 저장하는 모델
    /// </summary>
    public class BackupConfiguration
    {
        /// <summary>
        /// 백업할 소스 폴더 목록
        /// </summary>
        public List<string> SourceFolders { get; set; } = new List<string>();

        /// <summary>
        /// 백업 파일을 저장할 대상 폴더
        /// </summary>
        public string DestinationFolder { get; set; } = string.Empty;

        /// <summary>
        /// Google Drive 업로드 활성화 여부
        /// </summary>
        public bool EnableGoogleDrive { get; set; }

        /// <summary>
        /// Google Drive API Client ID
        /// </summary>
        public string GoogleClientId { get; set; } = string.Empty;

        /// <summary>
        /// Google Drive API Client Secret
        /// </summary>
        public string GoogleClientSecret { get; set; } = string.Empty;

        /// <summary>
        /// 자동 백업 활성화 여부
        /// </summary>
        public bool EnableAutoBackup { get; set; }

        /// <summary>
        /// 백업 주기 (Daily, Weekly, Monthly)
        /// </summary>
        public string BackupFrequency { get; set; } = "Daily";

        /// <summary>
        /// 백업 실행 시간
        /// </summary>
        public TimeSpan BackupTime { get; set; } = new TimeSpan(0, 0, 0);

        /// <summary>
        /// 주간 백업 시 요일 (0=일요일, 6=토요일)
        /// </summary>
        public int DayOfWeek { get; set; } = 0;

        /// <summary>
        /// 월간 백업 시 날짜 (1-31)
        /// </summary>
        public int DayOfMonth { get; set; } = 1;

        /// <summary>
        /// 테마 설정 (Dark/Light)
        /// </summary>
        public string Theme { get; set; } = "Dark";

        /// <summary>
        /// 백업에서 제외할 폴더 패턴 목록
        /// </summary>
        public List<string> ExcludedFolders { get; set; } = new List<string>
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
    }
}
