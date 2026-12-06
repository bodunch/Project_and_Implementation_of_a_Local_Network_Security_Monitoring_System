namespace AdminPanel.Common
{
    public class DiscoveryRequest
    {
        public string Magic { get; set; } = "MY_SYSTEM_DISCOVERY";
        public int Version { get; set; } = 1;
    }
}
