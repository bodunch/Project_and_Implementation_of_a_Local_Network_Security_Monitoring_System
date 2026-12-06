using System.Net;
using System.Net.Sockets;
using System.Text.Json;

namespace AdminPanel.Common
{
    public class ServerDiscoveryClient
    {
        private const int DiscoveryPort = 5005;

        public async Task<List<DiscoveryResponse>> FindServersAsync(CancellationToken cancellationToken = default)
        {
            var servers = new Dictionary<string, DiscoveryResponse>();

            using var udp = new UdpClient(AddressFamily.InterNetwork);

            udp.EnableBroadcast = true;

            var request = new DiscoveryRequest();

            byte[] data = JsonSerializer.SerializeToUtf8Bytes(request);

            var broadcastEndpoint = new IPEndPoint(IPAddress.Broadcast, DiscoveryPort);

            await udp.SendAsync(data, broadcastEndpoint, cancellationToken);

            // Чекаємо відповіді протягом 2 секунд.
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

            timeoutCts.CancelAfter(TimeSpan.FromSeconds(2));

            try
            {
                while (!timeoutCts.IsCancellationRequested)
                {
                    var result = await udp.ReceiveAsync(timeoutCts.Token);

                    var response = JsonSerializer.Deserialize<DiscoveryResponse>(result.Buffer);

                    if (response == null)
                        continue;

                    if (response.Magic != "MY_SYSTEM_DISCOVERY")
                        continue;

                    if (response.Version != 1)
                        continue;

                    if (string.IsNullOrWhiteSpace(response.ServerId))
                        continue;

                    if (!IPAddress.TryParse(
                        response.IpAddress, out var address))
                        continue;

                    if (address.AddressFamily != AddressFamily.InterNetwork)
                        continue;

                    if (response.ApiPort is < 1 or > 65535 ||
                        response.ScreenshotPort is < 1 or > 65535)
                        continue;

                    servers[response.ServerId] = response;
                }
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                // Час пошуку завершився.
            }

            cancellationToken.ThrowIfCancellationRequested();

            return servers.Values.ToList();
        }

    }
}
