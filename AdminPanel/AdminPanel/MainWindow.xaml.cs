using AdminPanel.Common;
using AdminPanel.Services.Charts;
using AdminPanel.Services.Commands;
using AdminPanel.Services.CPU;
using AdminPanel.Services.Monitoring;
using AdminPanel.Services.Procceses;
using AdminPanel.Services.Procceses.ThreatManager;
using AdminPanel.Services.RAM;
using AdminPanel.Services.Settings;
using AdminPanel.ViewModel;
using AdminPanel.ViewModel.SendCommand;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Net.Http;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace AdminPanel
{
    public partial class MainWindow : Window
    {
        private readonly HttpClient _httpClient;
        private string targetClientMachineName;

        private readonly ScreenReceiverService _screenReceiver;
        public string SelectedMachineName { get; set; }

        private readonly HistoryCommandsFile _historyCommandsFile = new HistoryCommandsFile();


        public MainWindow()
        {
            InitializeComponent();

            //новий
            _httpClient = new HttpClient();
            Loaded += MainWindow_Loaded;
            //всьо

            var cts = new CancellationToken();
            _ = BackgroundCheckerHash.HashCheckers(cts);

            

            //старий    
            //_httpClient = new HttpClient { BaseAddress = new Uri("http://localhost:5000/") };

            _screenReceiver = new ScreenReceiverService(5003, frame =>
            {
                Dispatcher.Invoke(() =>
                {
                    ClientScreenImage.Source = frame;
                });
            });

            _screenReceiver.StartListener();
        }

        //новий код
        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await ConnectToServerAsync();

            if (_httpClient.BaseAddress == null)
            {
                MessageBox.Show("Немає підключення до сервера!");
                return;
            }

            DataContext = new MainViewModel(_httpClient);
        }
        private async Task ConnectToServerAsync()
        {
            var discovery = new ServerDiscoveryClient();

            var servers = await discovery.FindServersAsync();

            if (servers.Count == 0)
            {
                MessageBox.Show("Сервер не знайдено!");
                return;
            }

            if (servers.Count > 1)
            {
                MessageBox.Show("Знайдено декілька серверів. Потрібно вибрати сервер.");
                return;
            }

            var server = servers[0];

            _httpClient.BaseAddress = new Uri(
                $"http://{server.IpAddress}:{server.ApiPort}/"
            );
        }
        //всьо

        private async void OpenClientInfo(object sender, RoutedEventArgs e)
        {
            if(sender is Button button && button.Tag != null)
            {
                AnalizingCpuActivity.ResetHistory();
                AnalizingRamActivity.ResetHistory();

                DynamicButtonsPanel.Visibility = Visibility.Visible;

                string tag = button.Tag.ToString()!;
                targetClientMachineName = button.Content.ToString()!;
                SelectedMachineName = targetClientMachineName;

                if (DataContext is MainViewModel mvm)
                {
                    await mvm.ClientInfo(tag, targetClientMachineName);
                }
            }  
        }
        
        private async void OpenDynamicClientInfo(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is string dataType)
            {
                OnDataTypeSelected(dataType);
            }
        }

        private async void OnDataTypeSelected(string dataType)
        {
            if (DataContext is MainViewModel viewModel && !string.IsNullOrEmpty(viewModel.SelectedClientId))
            {
                await viewModel.DetermineDataType(viewModel.SelectedClientId, dataType, dynamicInfoTextBox, cartesianChart);
            }
        }

        private async void SendStandartCommand(object sender, RoutedEventArgs e)
        {
            if(sender is Button button && button.Tag is string dataType)
            {
                if(DataContext is MainViewModel viewModel)
                {
                    await viewModel.DetermineCommand(targetClientMachineName, dataType, _httpClient);
                }
                
            }    
        }

        private async void SendAdminCommand(object sender, RoutedEventArgs e)
        {
            if(sender is Button button)
            {
                string command = TxtCustomCommand.Text.Trim();

                if (string.IsNullOrEmpty(command)) return;

                if(DataContext is MainViewModel viewModel)
                {
                    SendCommandToServer scs = new SendCommandToServer();
                    await scs.SendAdminCustomCommand(targetClientMachineName, _httpClient, command);
                    TxtCustomCommand.Clear();
                }
            }
        }

        private async void BtnStartStream_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(SelectedMachineName)) 
                return;
            _screenReceiver.StartShowing(SelectedMachineName);
        }

        private void BtnPauseStream_Click(object sender, RoutedEventArgs e)
        {
            _screenReceiver.StopShowing();
            ClientScreenImage.Source = null;
        }

        protected override void OnClosed(EventArgs e)
        {
            _screenReceiver.Dispose();
            base.OnClosed(e);
        }

        private void SearchClients_Btn(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel vm)
            {
                vm.SearchClients(SearchClients.Text);
            }
        }

        private void SearchClients_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                if (DataContext is MainViewModel vm)
                {
                    vm.SearchClients(SearchClients.Text);
                }

                e.Handled = true;
            }
        }

        private void ClearCommandTextBox(object sender, RoutedEventArgs e)
        {
            if(sender is Button)
            {
                TxtCustomCommand.Text= string.Empty;
            }
        }

        private void OpenHistoryWindow(object sender, RoutedEventArgs e)
        {
            var historyWindow = new CommandHistoryWindow(_historyCommandsFile)
            {
                Owner = this
            };

            historyWindow.Show();
        }

        private void OpenSettingsWindow(object sender, RoutedEventArgs e)
        {
            var settingsWindow = new SettingsWindow();
            settingsWindow.Show();
        }
    }
}