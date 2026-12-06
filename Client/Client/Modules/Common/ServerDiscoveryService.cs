using Client.Common;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;

namespace Client.Common
{
    public class ServerDiscoveryService : BackgroundService
    {
        private const int DiscoveryPort = 5005;

        private readonly IConfiguration _configuration;

        public ServerDiscoveryService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var udp = new UdpClient(new IPEndPoint(IPAddress.Any, DiscoveryPort));

            Console.WriteLine($"Discovery service listening on UDP {DiscoveryPort}");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var result = await udp.ReceiveAsync(stoppingToken);

                    var request = JsonSerializer.Deserialize<DiscoveryRequest>(result.Buffer);

                    if (request == null || request.Magic != "MY_SYSTEM_DISCOVERY" || request.Version != 1)
                    {
                        continue;
                    }

                    // Визначаємо IP сервера саме для цього клієнта.
                    string? localIp = GetLocalIpForRemote(result.RemoteEndPoint.Address);

                    if (localIp == null)
                        continue;

                    var response = new DiscoveryResponse
                    {
                        ServerId = _configuration["Server:ServerId"] ?? "UNCONFIGURED",

                        IpAddress = localIp,

                        ApiPort = 5000,

                        ScreenshotPort = 5004
                    };

                    byte[] responseData = JsonSerializer.SerializeToUtf8Bytes(response);

                    // Відповідаємо безпосередньо клієнту.
                    await udp.SendAsync(responseData,result.RemoteEndPoint);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Discovery error: {ex.Message}");
                }
            }
        }

        private static string? GetLocalIpForRemote(IPAddress remoteAddress)
        {
            try
            {
                using var socket = new Socket(AddressFamily.InterNetwork,SocketType.Dgram,ProtocolType.Udp);

                socket.Connect(new IPEndPoint(remoteAddress, 9));

                if (socket.LocalEndPoint is IPEndPoint local)
                {
                    return local.Address.ToString();
                }
            }
            catch
            {
                // Не вдалося визначити мережевий інтерфейс.
            }

            return null;
        }
    }
}
