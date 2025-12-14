using System.Web;

namespace CPSolutions.Models
{
    public class InvoiceFile
    {
        public int id { get; set; }
        public HttpPostedFileBase file { get; set; }
    }
}