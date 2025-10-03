namespace SapMiddleware.DTO
{
    public class SapNotificationResponse
    {
        public NotificationSapDto d { get; set; }
    }

    public class NotificationSapDto
    {
        public SapMetadata __metadata { get; set; }
        public string CompanyName { get; set; }
        public string Name1 { get; set; }
        public string Ernam { get; set; }
        public string Name2 { get; set; }
        public string StateText { get; set; }
        public string TopicText { get; set; }
        public string NotifNo { get; set; }
        public string NotifText { get; set; }
        public string State { get; set; }
        public string Erdat { get; set; }
        public string Erzet { get; set; }
        public string Bukrs { get; set; }
        public string NotifType { get; set; }
        public string Topic { get; set; }

        public SapNotifItemCollection NotifHeaderToNotifItem { get; set; }
        public SapServiceReturnCollection NotifHeaderToServiceReturnItem { get; set; }
    }

    public class SapMetadata
    {
        public string id { get; set; }
        public string uri { get; set; }
        public string type { get; set; }
    }

    public class SapNotifItemCollection
    {
        public List<SapNotifItem> results { get; set; }
    }

    public class SapNotifItem
    {
        public SapMetadata __metadata { get; set; }
        public string Name1 { get; set; }
        public string NotifNo { get; set; }
        public string Erdat { get; set; }
        public string Name2 { get; set; }
        public string Erzet { get; set; }
        public string Ernam { get; set; }
        public string Note { get; set; }
    }

    public class SapServiceReturnCollection
    {
        public List<object> results { get; set; }
    }
}
