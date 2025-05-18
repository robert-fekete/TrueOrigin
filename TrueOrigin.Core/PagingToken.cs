using System.Text;
using System.Text.Json;

namespace TrueOrigin.Core
{
    public class PagingToken
    {
        public PagingToken(string encodedToken)
        {
            (var date, var offset) = DecodeToken(encodedToken);
            Date = date;
            Offset = offset;
        }

        public PagingToken(DateTime date, int offset)
        {
            Date = date;
            Offset = offset;
        }

        public DateTime Date { get; }
        public int Offset { get; }

        public string EncodeToken()
        {
            var json = JsonSerializer.Serialize(new { Date, Offset });
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(json))
                         .Replace('+', '-')
                         .Replace('/', '_');
        }

        private (DateTime, int) DecodeToken(string encodedToken)
        {
            var base64 = encodedToken.Replace('_', '/').Replace('-', '+');
            var data = Convert.FromBase64String(base64);
            var json = Encoding.UTF8.GetString(data);
            
            using(var doc = JsonDocument.Parse(json))
            {
                var root = doc.RootElement;
                var date = root.GetProperty("Date").GetDateTime();
                var offset = root.GetProperty("Offset").GetInt32();

                return (date, offset);
            }

        }
    }
}
