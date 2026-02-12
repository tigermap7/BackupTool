using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using BackupTool.ViewModels;

namespace BackupTool
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            
            // 프로그램 종료 시 자동 저장
            Closing += MainWindow_Closing;
            
            // 로그 자동 스크롤 설정
            Loaded += MainWindow_Loaded;
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel viewModel)
            {
                // LogMessages 컬렉션 변경 시 자동 스크롤
                viewModel.LogMessages.CollectionChanged += LogMessages_CollectionChanged;
            }
        }

        private void LogMessages_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            // 새 항목이 추가되면 스크롤을 맨 아래로 이동
            if (e.Action == NotifyCollectionChangedAction.Add && LogListBox.Items.Count > 0)
            {
                // 마지막 항목으로 스크롤
                LogListBox.ScrollIntoView(LogListBox.Items[^1]);
            }
        }

        private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
        {
            if (DataContext is MainViewModel viewModel)
            {
                viewModel.AutoSaveSettings();
            }
        }

        private void ClientSecretBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel viewModel && sender is PasswordBox passwordBox)
            {
                viewModel.GoogleClientSecret = passwordBox.Password;
            }
        }
    }
}