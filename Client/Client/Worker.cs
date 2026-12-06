using Client.Modules.Monitoring;
using Client.Modules.PCInfo;
using Client.Modules.PowerShell;
using Client.Modules.PowerShell.Service;
using Client.Modules.ServerSend.DynamicData;
using Client.Modules.ServerSend.StaticData;
using System.Net.Http;
using System.Net.Http.Json;
using System.Runtime.Versioning;
using Client.Common;

namespace Client
{
    public class Worker : BackgroundService
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public Worker(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        //новий
        [SupportedOSPlatform("windows")]
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var discovery = new ServerDiscoveryClient();

            string? serverAddress = null;

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    // Шукаємо сервер.
                    var servers = await discovery.FindServersAsync(stoppingToken);

                    if (servers.Count == 0)
                    {
                        Console.WriteLine("Server not found.");

                        await Task.Delay(5000, stoppingToken);
                        continue;
                    }

                    if (servers.Count > 1)
                    {
                        Console.WriteLine("Multiple servers found. Configuration required.");

                        await Task.Delay(10000, stoppingToken);
                        continue;
                    }

                    var server = servers[0];

                    serverAddress =$"http://{server.IpAddress}:{server.ApiPort}/";

                    Console.WriteLine($"Server found: {serverAddress}");

                    using var client = _httpClientFactory.CreateClient();

                    client.BaseAddress = new Uri(serverAddress);

                    // Перевіряємо, чи дійсно API працює.
                    var health = await client.GetAsync("api/health",stoppingToken);

                    if (!health.IsSuccessStatusCode)
                    {
                        await Task.Delay(5000, stoppingToken);
                        continue;
                    }

                    // Тут запускається твоя логіка.
                    await RunClientModulesAsync(client,stoppingToken);

                    // Якщо основна логіка завершилася,
                    // повторюємо пошук.
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    Console.WriteLine(ex.Message);

                    await Task.Delay(5000, stoppingToken);
                }
            }
        }

        private async Task RunClientModulesAsync(HttpClient client, CancellationToken stoppingToken)
        {
            var systemInfoModule = new SystemInfo();

            var data = systemInfoModule.GetSystemInfo();

            await client.PostAsJsonAsync("api/system", data, stoppingToken);

            // Тут додаєш інші свої модулі:
            // CPU, RAM, команди, heartbeat тощо.

            SendSystemInfoToServer sendSysInfo = new SendSystemInfoToServer();
            await sendSysInfo.SendStaticDataToServerAsync(client, stoppingToken);

            SendComputerInfoToServer sendCompInfo = new SendComputerInfoToServer();
            await sendCompInfo.SendStaticDataToServerAsync(client, stoppingToken);

            SendCPUInfoToServer sendCPUInfo = new SendCPUInfoToServer();
            await sendCPUInfo.SendStaticDataToServerAsync(client, stoppingToken);

            SendRAMInfoToServer sendRAMInfo = new SendRAMInfoToServer();
            await sendRAMInfo.SendStaticDataToServerAsync(client, stoppingToken);


            var screenServer = new ScreenStreamServer();
            var screenTask = Task.Run(() => screenServer.SendingScreensToAdmin(stoppingToken), stoppingToken);


            SendCurrentCPUInfoToServer sendCurrCPUInfo = new SendCurrentCPUInfoToServer();
            SendCurrentRAMInfoToServer sendCurrRAMInfo = new SendCurrentRAMInfoToServer();
            SendProcessesInfoToServer sendProcessInfo = new SendProcessesInfoToServer();
            SendAdaptersInfoToServer sendApaptersInfo = new SendAdaptersInfoToServer();
            SendConnectionInfoToServer sendConnectionsInfo = new SendConnectionInfoToServer();
            SendPortInfoToServer sendPortInfo = new SendPortInfoToServer();
            SendApplicationsInfoToServer sendApplicationsInfo = new SendApplicationsInfoToServer();


            CommandListenerService commandModule = new CommandListenerService();


            while (!stoppingToken.IsCancellationRequested)
            {
                await sendCurrCPUInfo.SendDynamicDataToServerAsync(client, stoppingToken);
                await sendCurrRAMInfo.SendDynamicDataToServerAsync(client, stoppingToken);
                await sendProcessInfo.SendDynamicDataToServerAsync(client, stoppingToken);
                await sendApaptersInfo.SendDynamicDataToServerAsync(client, stoppingToken);
                await sendConnectionsInfo.SendDynamicDataToServerAsync(client, stoppingToken);
                await sendPortInfo.SendDynamicDataToServerAsync(client, stoppingToken);
                await sendApplicationsInfo.SendDynamicDataToServerAsync(client, stoppingToken);

                await commandModule.CheckAndExecuteAsync(client, stoppingToken);

                await Task.Delay(1000, stoppingToken);
            }
        }



        //Попередній код 

        //[SupportedOSPlatform("windows")]
        //protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        //{
        //    using var client = _httpClientFactory.CreateClient();

        //    client.BaseAddress = new Uri("http://localhost:5000/");

        //    SendSystemInfoToServer sendSysInfo = new SendSystemInfoToServer();
        //    await sendSysInfo.SendStaticDataToServerAsync(client, stoppingToken);

        //    SendComputerInfoToServer sendCompInfo = new SendComputerInfoToServer();
        //    await sendCompInfo.SendStaticDataToServerAsync(client, stoppingToken);

        //    SendCPUInfoToServer sendCPUInfo = new SendCPUInfoToServer();
        //    await sendCPUInfo.SendStaticDataToServerAsync(client, stoppingToken);

        //    SendRAMInfoToServer sendRAMInfo = new SendRAMInfoToServer();
        //    await sendRAMInfo.SendStaticDataToServerAsync(client, stoppingToken);


        //    var screenServer = new ScreenStreamServer();
        //    var screenTask = Task.Run(() => screenServer.SendingScreensToAdmin(stoppingToken), stoppingToken);


        //    SendCurrentCPUInfoToServer sendCurrCPUInfo = new SendCurrentCPUInfoToServer();
        //    SendCurrentRAMInfoToServer sendCurrRAMInfo = new SendCurrentRAMInfoToServer();
        //    SendProcessesInfoToServer sendProcessInfo = new SendProcessesInfoToServer();
        //    SendAdaptersInfoToServer sendApaptersInfo = new SendAdaptersInfoToServer();
        //    SendConnectionInfoToServer sendConnectionsInfo = new SendConnectionInfoToServer();
        //    SendPortInfoToServer sendPortInfo = new SendPortInfoToServer();
        //    SendApplicationsInfoToServer sendApplicationsInfo = new SendApplicationsInfoToServer();


        //    CommandListenerService commandModule = new CommandListenerService();


        //    while (!stoppingToken.IsCancellationRequested)
        //    {
        //        await sendCurrCPUInfo.SendDynamicDataToServerAsync(client, stoppingToken);
        //        await sendCurrRAMInfo.SendDynamicDataToServerAsync(client, stoppingToken);
        //        await sendProcessInfo.SendDynamicDataToServerAsync(client, stoppingToken);
        //        await sendApaptersInfo.SendDynamicDataToServerAsync(client, stoppingToken);
        //        await sendConnectionsInfo.SendDynamicDataToServerAsync(client, stoppingToken);
        //        await sendPortInfo.SendDynamicDataToServerAsync(client, stoppingToken);
        //        await sendApplicationsInfo.SendDynamicDataToServerAsync (client, stoppingToken);

        //        await commandModule.CheckAndExecuteAsync(client, stoppingToken);

        //        await Task.Delay(1000, stoppingToken);
        //    }
        //}
    }
}
