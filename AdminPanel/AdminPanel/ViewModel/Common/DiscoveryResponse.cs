namespace AdminPanel.Common
{
    public class DiscoveryResponse
    {
        public string Magic { get; set; } = "MY_SYSTEM_DISCOVERY";
        public int Version { get; set; } = 1;

        public string ServerId { get; set; } = "";

        public string IpAddress { get; set; } = "";

        public int ApiPort { get; set; } = 5000;

        public int ScreenshotPort { get; set; } = 5004;
    }
}
