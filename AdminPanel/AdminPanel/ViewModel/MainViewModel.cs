using AdminPanel.Model;
using AdminPanel.Services.Charts;
using AdminPanel.ViewModel;
using AdminPanel.ViewModel.DnmDataFromServer;
using AdminPanel.ViewModel.SendCommand;
using LiveChartsCore.SkiaSharpView.WPF;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics.Contracts;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using AdminPanel.Common;

namespace AdminPanel.ViewModel
{
    public class MainViewModel 
    {
        public ObservableCollection<Clients> ClientsItem { get; set; } = new();
        private ICollectionView _clientsView;

        public StaticInfoTextBox staticInfoTextBox { get; set; } = new();

        public string SelectedClientId { get; private set; }
        public string SelectedMachineName { get; private set; }

        private CancellationTokenSource? _streamCts;

        //новий
        public ObservableCollection<DiscoveryResponse> AvailableServers { get; set; } = new();
        public DiscoveryResponse? SelectedServer { get; set; }
        public string ServerStatus { get; set; } = "Сервер не знайдено";

        private readonly HttpClient _httpClient;
        //всьо

        public MainViewModel(HttpClient httpClient)
        {
            //новий
            _httpClient = httpClient;
            //всьо
            _clientsView = CollectionViewSource.GetDefaultView(ClientsItem);

            _ = StartPollingAsync();


        }

        //новий код
        private readonly ServerDiscoveryClient _discovery = new();

        public async Task FindServersAsync()
        {
            try
            {
                ServerStatus = "Пошук сервера...";

                AvailableServers.Clear();

                var servers = await _discovery.FindServersAsync();

                foreach (var server in servers)
                {
                    AvailableServers.Add(server);
                }

                if (servers.Count == 0)
                {
                    ServerStatus = "Сервер не знайдено";
                    return;
                }

                if (servers.Count == 1)
                {
                    SelectedServer = servers[0];

                    ServerStatus = $"Знайдено: {servers[0].IpAddress}";

                    return;
                }

                ServerStatus = $"Знайдено серверів: {servers.Count}. Оберіть потрібний.";
            }
            catch (Exception ex)
            {
                ServerStatus = $"Помилка: {ex.Message}";
            }
        }
        //всьо

        private async Task StartPollingAsync()
        {
            //новий
            while (true)
            {
                try
                {
                    using HttpResponseMessage response =
                        await _httpClient.GetAsync("api/clients");

                    if (response.IsSuccessStatusCode)
                    {
                        var clientsList =
                            await response.Content.ReadFromJsonAsync<List<Clients>>();

                        if (clientsList != null)
                        {
                            ClientsItem.Clear();

                            foreach (var c in clientsList)
                            {
                                if (!ClientsItem.Any(existing => existing.Id == c.Id))
                                {
                                    ClientsItem.Add(new Clients
                                    {
                                        Id = c.Id,
                                        MachineName = c.MachineName
                                    });
                                }
                            }

                            _clientsView.Refresh();
                        }
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine(
                        $"Polling error: {ex.Message}");
                }

                await Task.Delay(5000);
            }

            //старий
            //using HttpClient client = new HttpClient();

            //while (true)
            //{
            //    try
            //    {
            //        HttpResponseMessage response = await client.GetAsync("http://localhost:5000/api/clients");

            //        if (response.IsSuccessStatusCode)
            //        {
            //            var clientsList = await response.Content.ReadFromJsonAsync<List<Clients>>();

            //            if (clientsList != null)
            //            {
            //                ClientsItem.Clear();

            //                foreach (var c in clientsList)
            //                {
            //                    if (!ClientsItem.Any(existing => existing.Id == c.Id))
            //                    {
            //                        ClientsItem.Add(new Clients { Id = c.Id, MachineName = c.MachineName });
            //                    }
            //                }
            //                _clientsView.Refresh();
            //            }
            //        }
            //    }
            //    catch
            //    {

            //    }

            //    await Task.Delay(5000);
            //}
        }

        private CancellationTokenSource? _currentCts;

        public async Task ClientInfo(string Id, string MachineName)
        {
            SelectedClientId = Id;
            SelectedMachineName = MachineName;

            using HttpClient client = new HttpClient();

            try
            {
                HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/clients/staticinfo/system");
                request.Headers.Add("ClientId", Id);

                HttpResponseMessage response = await client.SendAsync(request);

                var systemInfo = await response.Content.ReadFromJsonAsync<SystemInfo>();

                if (systemInfo != null)
                {
                    staticInfoTextBox.SystemInfoText = $"OS: {systemInfo.OperatingSystem}\n" +
                                 $"Version: {systemInfo.Version}\n" +
                                 $"Pc Name: {systemInfo.ComputerName}\n" +
                                 $"User: {systemInfo.RegisteredUser}\n" +
                                 $"Last Boot Time: {systemInfo.LastBootTime}";
                }
                else
                {
                    staticInfoTextBox.SystemInfoText = "Data not found!";
                }
            }
            catch
            {

            }

            try
            {
                HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/clients/staticinfo/computer");
                request.Headers.Add("ClientId", Id);

                HttpResponseMessage response = await client.SendAsync(request);

                var copmuterInfo = await response.Content.ReadFromJsonAsync<ComputerInfo>();

                if (copmuterInfo != null)
                {
                    staticInfoTextBox.ComputerInfoText = $"Manufacturer: {copmuterInfo.Manufacturer}\n" +
                                 $"PC Model: {copmuterInfo.PCModel}\n" +
                                 $"System Type: {copmuterInfo.SystemType}\n" +
                                 $"Count of Cpu: {copmuterInfo.CountOfCpu}\n" +
                                 $"System Start at: {copmuterInfo.SystemStart}" +
                                 $"Status of Start: {copmuterInfo.StatusOfStart}";
                }
                else
                {
                    staticInfoTextBox.ComputerInfoText = "Data not found!";
                }
            }
            catch
            {

            }

            try
            {
                HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/clients/staticinfo/cpu");
                request.Headers.Add("ClientId", Id);

                HttpResponseMessage response = await client.SendAsync(request);

                var cpuInfo = await response.Content.ReadFromJsonAsync<CpuInfo>();

                if (cpuInfo != null)
                {
                    staticInfoTextBox.CpuInfoText = $"CPU Name: {cpuInfo.CPUName}\n" +
                                 $"Manufacturer: {cpuInfo.Manufacturer}\n" +
                                 $"Num of Cores: {cpuInfo.NumOfCores}\n" +
                                 $"Num of Streams: {cpuInfo.NumOfStreams}";
                }
                else
                {
                    staticInfoTextBox.CpuInfoText = "Data not found!";
                }
            }
            catch
            {

            }

            try
            {
                HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, "http://localhost:5000/api/clients/staticinfo/ram");
                request.Headers.Add("ClientId", Id);

                HttpResponseMessage response = await client.SendAsync(request);

                var ramInfo = await response.Content.ReadFromJsonAsync<RamInfo>();

                if (ramInfo != null)
                {
                    staticInfoTextBox.RamInfoText = $"RAM Type: {ramInfo.Type}\n" +
                                 $"Part Number: {ramInfo.PartNumber}\n" +
                                 $"Frequency: {ramInfo.Frequency}\n" +
                                 $"Memory Count: {ramInfo.MemoryCount}";
                }
                else
                {
                    staticInfoTextBox.RamInfoText = "Data not found!";
                }
            }
            catch
            {

            }
        }

        public async Task DetermineDataType(string Id, string DataType, RichTextBox targetRichTextBox, CartesianChart _CartesianChart)
        {
            _currentCts?.Cancel();
            _currentCts = new CancellationTokenSource();
            var token = _currentCts.Token;

            staticInfoTextBox.DnmInfoText = string.Empty;
            targetRichTextBox.Document.Blocks.Clear();

            CpuChart.ClearChart();
            RamChart.ClearChart();
            ProcessesChart.ClearChart();
            PortsChart.ClearChart();
            ConnectsChart.ClearChart();
            AppChart.ClearChart();
            AdaptersChart.ClearChart();

            switch (DataType)
            {
                case "CpuInfo":
                    DnmCpuInfoResp dnmCpu = new DnmCpuInfoResp(targetRichTextBox, _httpClient);
                    _ = dnmCpu.TakeData(Id, token);

                    CpuChart cpuChart = new CpuChart(_CartesianChart);
                    _ = cpuChart.TakeDataForChart(Id, token);

                    break;

                case "RamInfo":
                    DnmRamInfoResp dnmRam = new DnmRamInfoResp(targetRichTextBox, _httpClient);
                    _ = dnmRam.TakeData(Id, token);

                    RamChart ramChart = new RamChart(_CartesianChart);
                    _ = ramChart.TakeDataForChart(Id, token);
                    break;

                case "ProcessInfo":
                    DnmProcInfoResp dnmProc = new DnmProcInfoResp(targetRichTextBox, _httpClient);
                    _ = dnmProc.TakeData(Id, token);

                    ProcessesChart processChart = new ProcessesChart(_CartesianChart);
                    _ = processChart.TakeDataForChart(Id, token);
                    break;

                case "PortsInfo":
                    DnmPortsInfoResp dnmPorts = new DnmPortsInfoResp(targetRichTextBox, _httpClient);
                    _ = dnmPorts.TakeData(Id, token);

                    PortsChart portsChart = new PortsChart(_CartesianChart);
                    _ = portsChart.TakeDataForChart(Id, token);
                    break;

                case "ConnectionsInfo":
                    DnmConnectInfoResp dnmConnect = new DnmConnectInfoResp(targetRichTextBox, _httpClient);
                    _ = dnmConnect.TakeData(Id, token);

                    ConnectsChart connectsChart = new ConnectsChart(_CartesianChart);
                    _ = connectsChart.TakeDataForChart(Id, token);
                    break;

                case "ApplicationsInfo":
                    //новий
                    DnmAppInfoResp dnmApp = new DnmAppInfoResp(targetRichTextBox, _httpClient);

                    //DnmAppInfoResp dnmApp = new DnmAppInfoResp(targetRichTextBox);
                    _ = dnmApp.TakeData(Id, token);

                    AppChart appChart = new AppChart(_CartesianChart);
                    _ = appChart.TakeDataForChart(Id, token);
                    break;

                case "AdaptersInfo":
                    //новий
                    DnmAdaptersInfoResp dnmAdapter = new DnmAdaptersInfoResp(targetRichTextBox, _httpClient);
                    
                    //DnmAdaptersInfoResp dnmAdapter = new DnmAdaptersInfoResp(targetRichTextBox);
                    _ = dnmAdapter.TakeData(Id, token);

                    AdaptersChart adaChart = new AdaptersChart(_CartesianChart);
                    _ = adaChart.TakeDataForChart(Id, token);
                    break;

                default:
                    break;
            }
        }

        public async Task DetermineCommand(string machineName, string DataType, HttpClient httpClient)
        {
            SendCommandToServer sc = new SendCommandToServer();

            switch(DataType)
            {
                case "BtnPowerOff":
                    _ = sc.SendCommandPowerOff(machineName, httpClient);
                    break;

                case "BtnReboot":
                    _ = sc.SendCommandReboot(machineName, httpClient);
                    break;

                case "BtnNetwork":
                    _ = sc.SendCommandNetworOff(machineName, httpClient);    
                    break;

                default:
                    break;
            }
        }

        public void SearchClients(string searchText)
        {
            searchText = searchText?.Trim() ?? string.Empty;

            _clientsView.Filter = item =>
            {
                if (string.IsNullOrWhiteSpace(searchText))
                    return true;

                if (item is Clients client)
                {
                    return client.MachineName?.Contains(
                        searchText,
                        StringComparison.OrdinalIgnoreCase) == true;
                }

                return true;
            };

            if (_clientsView.IsEmpty)
            {
                _clientsView.Filter = null;
            }
        }
    }
}
