using CPSolutions.Models;
using System;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web.Mvc;

namespace CPSolutions.Controllers
{

    public class HomeController : Controller
    {
        private CPSDBEntities db = new CPSDBEntities();
        public ActionResult Index()
        {
            if (Request.IsAjaxRequest())
            {
                ViewBag.EmployeeCount = db.Users.Count(user => user.Role == "Employee"); // Assuming "UserType" is a property
                ViewBag.OpenBidsCount = db.Bid.Count(user => user.BidStatus == "Open"); // Assuming "UserType" is a property
                ViewBag.AcceptedBidsCount = db.AcceptedBids.Count(); // Assuming "UserType" is a property
                ViewBag.SuppliersCount = db.Users.Count(user => user.Role == "Supplier"); // Assuming "UserType" is a property
                ViewBag.Product = db.Product.Count();
                ViewBag.Service = db.Service.Count();
                ViewBag.Invoice = db.Invoice.Count();


                ViewBag.PendingContract = db.Contract.Count(x => x.Status == "Pending") + db.ServiceContract.Count(x => x.Status == "Pending");
                ViewBag.ActiveContract = db.Contract.Count(x => x.Status == "Active") + db.ServiceContract.Count(x => x.Status == "Active");
                ViewBag.FinishedContract = db.Contract.Count(x => x.Status == "Finished") + db.ServiceContract.Count(x => x.Status == "Finished");


                // Return partial view for Ajax request
                return PartialView("_Index");
            }
            // Return full view for non-Ajax request
            return View();
        }

        [HttpPost]
        public async Task<ActionResult> ApiPage(string query)
        {
            string Query = $"buy {query} in Lahore";
            string apiKey = "0965e95af4mshbadda209176eebdp18e827jsndc5aa3201ea9"; // Replace with your actual API key
            string apiUrl = $"https://google-search74.p.rapidapi.com/?query={Query}&limit=10&related_keywords=true";

            try
            {
                var client = new HttpClient();
                var request = new HttpRequestMessage
                {
                    Method = HttpMethod.Get,
                    RequestUri = new Uri(apiUrl),
                    Headers =
                {
                    { "X-RapidAPI-Key", apiKey },
                    { "X-RapidAPI-Host", "google-search74.p.rapidapi.com" },
                },
                };

                using (var response = await client.SendAsync(request))
                {
                    response.EnsureSuccessStatusCode();
                    string responseBody = await response.Content.ReadAsStringAsync();

                    // Return JSON response directly
                    return Json(responseBody, JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {
                // Handle any exceptions
                return Json(new { error = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

    }

}

