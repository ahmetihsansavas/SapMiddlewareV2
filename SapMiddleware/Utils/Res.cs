namespace SapMiddleware.Utils
{
    public class Res
    {
        public Res()
        {
            this.response = null;
            message = "";
        }

        public string code { get; set; }
        public string message { get; set; }
        public object response { get; set; }
        public int errorCode { get; set; }
    }
}
