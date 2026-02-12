using System;
using System.IO;
using BackupTool.Models;
using Newtonsoft.Json;

namespace BackupTool.Services
{
    /// <summary>
    /// 설정 저장/로드를 처리하는 서비스
    /// </summary>
    public class ConfigurationService
    {
        private readonly string _configPath;

        public ConfigurationService()
        {
            string appDataPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "BackupTool");
            
            Directory.CreateDirectory(appDataPath);
            _configPath = Path.Combine(appDataPath, "config.json");
        }

        /// <summary>
        /// 설정을 파일에 저장합니다
        /// </summary>
        /// <param name="config">저장할 설정</param>
        public void SaveConfiguration(BackupConfiguration config)
        {
            if (config == null)
                throw new ArgumentNullException(nameof(config));

            try
            {
                string json = JsonConvert.SerializeObject(config, Formatting.Indented);
                File.WriteAllText(_configPath, json);
            }
            catch (Exception ex)
            {
                throw new Exception($"설정 저장 실패: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 파일에서 설정을 로드합니다
        /// </summary>
        /// <returns>로드된 설정 또는 기본 설정</returns>
        public BackupConfiguration LoadConfiguration()
        {
            try
            {
                if (File.Exists(_configPath))
                {
                    string json = File.ReadAllText(_configPath);
                    var config = JsonConvert.DeserializeObject<BackupConfiguration>(json);
                    return config ?? CreateDefaultConfiguration();
                }
            }
            catch (Exception ex)
            {
                // 설정 파일 로드 실패 시 기본 설정 반환
                System.Diagnostics.Debug.WriteLine($"설정 로드 실패: {ex.Message}");
            }

            return CreateDefaultConfiguration();
        }

        /// <summary>
        /// 기본 설정을 생성합니다
        /// </summary>
        private BackupConfiguration CreateDefaultConfiguration()
        {
            return new BackupConfiguration
            {
                BackupFrequency = "Daily",
                BackupTime = new TimeSpan(2, 0, 0), // 새벽 2시
                DayOfWeek = 0, // 일요일
                DayOfMonth = 1 // 매월 1일
            };
        }

        /// <summary>
        /// 설정 파일이 존재하는지 확인합니다
        /// </summary>
        public bool ConfigurationExists()
        {
            return File.Exists(_configPath);
        }

        /// <summary>
        /// 설정 파일을 삭제합니다
        /// </summary>
        public void DeleteConfiguration()
        {
            if (File.Exists(_configPath))
            {
                try
                {
                    File.Delete(_configPath);
                }
                catch (Exception ex)
                {
                    throw new Exception($"설정 삭제 실패: {ex.Message}", ex);
                }
            }
        }
    }
}
