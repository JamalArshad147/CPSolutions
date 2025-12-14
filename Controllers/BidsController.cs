using CPSolutions.Models;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web.Mvc;

namespace CPSolutions.Controllers
{
    public class BidsController : Controller
    {
        private CPSDBEntities db = new CPSDBEntities();

        // GET: Bids
        public ActionResult Index()
        {
            string userRole = LoginViewModel.GetUserRole(User.Identity.Name);
            int userId = LoginViewModel.GetUserId(User.Identity.Name);
            List<Bid> bids;
            if (userRole == "Employee")
            {

                bids = db.Bid.Include(b => b.Users).Where(b => b.EmployeeId == userId).ToList();
                return PartialView(bids);
            }

            bids = db.Bid.Include(b => b.Users).ToList();
            return PartialView(bids);
        }

        public ActionResult Biddings(int id)
        {
            Bid bid = db.Bid.Find(id);
            List<ProductBid> products;
            List<ServiceBid> services;

            if (bid.BidType == "Product")
            {
                products = db.ProductBid.Include(p => p.Bid).Include(p => p.Users).Where(x => x.BidId == id).OrderBy(m => m.BidAmount).ThenBy(m => m.DeliveryTime).ToList();
                return PartialView("ProductBiddings", products);
            }
            else if (bid.BidType == "Service")
            {
                services = db.ServiceBid.Include(p => p.Bid).Include(p => p.Users).Where(x => x.BidId == id).OrderBy(m => m.BidAmount).ThenBy(m => m.DeliveryTime).ToList();
                return PartialView("ServiceBiddings", services);
            }

            return PartialView();
        }

        public JsonResult UserBids(int userId)
        {
            UserBids userBids = db.UserBids.Include(b => b.Users).FirstOrDefault(x => x.UserId == userId);

            var Bids = userBids;

            var json = JsonConvert.SerializeObject(Bids);

            return Json(json, JsonRequestBehavior.AllowGet);
        }


        public ActionResult BidNow(int id)
        {

            var bid = db.Bid.Include(b => b.Users).FirstOrDefault(x => x.BidId == id);
            return PartialView(bid);
        }

        [HttpPost]
        public JsonResult BidNow(Bid bid)
        {
            int userId = LoginViewModel.GetUserId(User.Identity.Name);
            try
            {
                // Check if the user has already placed a bid
                var alreadyBidded = db.UserBids.FirstOrDefault(x => x.UserId == userId && x.ProductBidId == bid.BidId);

                if (alreadyBidded != null)
                {
                    // Return JSON response indicating that the user has already bid
                    return Json("Already Bidded!", JsonRequestBehavior.AllowGet);
                }

                // Check if the bid exists
                if (bid != null)
                {
                    string bidType = bid.BidType;

                    if (bidType == "Product")
                    {
                        // Create a new ProductBid object and populate its properties
                        ProductBid productBid = new ProductBid()
                        {
                            SupplierId = userId,
                            BidId = bid.BidId,
                            BidAmount = bid.BidAmount,
                            BidStatus = bid.BidStatus,
                            DeliveryTime = bid.DeliveryTime,
                            Description = bid.BidDescription
                        };

                        UserBids userBid = new UserBids()
                        {
                            ProductBidId = bid.BidId,
                            UserId = userId,
                            SubmissionDateTime = DateTime.Now,
                        };

                        // Add the ProductBid to the database context and save changes
                        db.ProductBid.Add(productBid);
                        db.UserBids.Add(userBid);
                        db.SaveChanges();

                        // Return a JSON response indicating success
                        return Json("Submitted!", JsonRequestBehavior.AllowGet);
                    }
                    else if (bidType == "Service")
                    {
                        ServiceBid serviceBid = new ServiceBid()
                        {
                            SupplierId = userId,
                            BidId = bid.BidId,
                            BidAmount = bid.BidAmount,
                            BidStatus = bid.BidStatus,
                            DeliveryTime = bid.DeliveryTime,
                            Description = bid.BidDescription
                        };

                        UserBids userBid = new UserBids()
                        {
                            ProductBidId = bid.BidId,
                            UserId = userId,
                            SubmissionDateTime = DateTime.Now,
                        };

                        db.ServiceBid.Add(serviceBid);
                        db.UserBids.Add(userBid);
                        db.SaveChanges();

                        // Return a JSON response indicating success
                        return Json("Submitted!", JsonRequestBehavior.AllowGet);
                    }
                    else
                    {
                        // Return a JSON response indicating unsupported bid type
                        return Json("Unsupported bid type!", JsonRequestBehavior.AllowGet);
                    }
                }
                else
                {
                    // Return a JSON response indicating bid not found
                    return Json("Bid not found!", JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {
                // Log the exception for further investigation
                // You may also return an appropriate error response to the client
                return Json(ex.Message, JsonRequestBehavior.AllowGet);
            }
        }



        [HttpPost]
        public ActionResult GetProductsOrServices(string ListType)
        {
            if (ListType == "Product")
            {
                var products = db.Product.Include(x => x.Users).ToList();
                var jsonProductList = new List<object>();

                foreach (var product in products)
                {
                    var jsonProduct = new
                    {
                        Name = product.ProductName,
                        Price = product.Price,
                        Description = product.Description,
                        Username = product.Users.Username,
                        Phone = product.Users.Phone,
                        Location = product.Users.Location,

                    };

                    jsonProductList.Add(jsonProduct);
                }

                var serializedProducts = JsonConvert.SerializeObject(jsonProductList);
                return Json(serializedProducts, JsonRequestBehavior.AllowGet);
            }
            else if (ListType == "Service")
            {
                var services = db.Service.Include(x => x.Users).ToList();
                var jsonServiceList = new List<object>();

                foreach (var service in services)
                {
                    var jsonService = new
                    {
                        Name = service.ServiceName,
                        Price = service.Price,
                        Description = service.Description,
                        Username = service.Users.Username,
                        Phone = service.Users.Phone,
                        Location = service.Users.Location,

                    };

                    jsonServiceList.Add(jsonService);
                }

                var serializedServices = JsonConvert.SerializeObject(jsonServiceList);
                return Json(serializedServices, JsonRequestBehavior.AllowGet);
            }
            else
            {
                return Json(false, JsonRequestBehavior.AllowGet);
            }
        }

        // GET: Bids/Create
        public ActionResult Create()
        {
            ViewBag.ListForBidStatus = new List<String>() { "Open", "Closed" };

            return PartialView();
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(Bid bid)
        {
            if (ModelState.IsValid)
            {
                bid.EmployeeId = LoginViewModel.GetUserId(User.Identity.Name);
                db.Bid.Add(bid);
                db.SaveChanges();

                return Json(true, JsonRequestBehavior.AllowGet);
            }

            ViewBag.EmployeeId = new SelectList(db.Users, "UserId", "Status", bid.EmployeeId);
            return Json(false, JsonRequestBehavior.AllowGet);
        }


        public ActionResult Edit(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Bid bid = db.Bid.Find(id);
            if (bid == null)
            {
                return HttpNotFound();
            }
            ViewBag.ListForBidStatus = new List<String>() { "Open", "Closed" };
            ViewBag.ListForBidType = new List<String>() { "Product", "Service" };
            return PartialView(bid);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(Bid bid)
        {
            if (ModelState.IsValid)
            {
                db.Entry(bid).State = EntityState.Modified;
                db.SaveChanges();
                return Json(true, JsonRequestBehavior.AllowGet);
            }
            return Json(false, JsonRequestBehavior.AllowGet);
        }

        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Bid bid = db.Bid.Find(id);
            if (bid == null)
            {
                return HttpNotFound();
            }
            return PartialView(bid);
        }

        // POST: Bids/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Bid bid = db.Bid.Find(id);
            if (bid != null)
            {
                db.Bid.Remove(bid);
                db.SaveChanges();
                return Json(true, JsonRequestBehavior.AllowGet);
            }
            return Json(false, JsonRequestBehavior.AllowGet);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
