using CPSolutions.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web.Mvc;

namespace CPSolutions.Controllers
{
    public class ProductBidsController : Controller
    {
        private CPSDBEntities db = new CPSDBEntities();
        private static readonly object acceptLock = new object();


        public ActionResult Index()
        {
            int id = LoginViewModel.GetUserId(User.Identity.Name);
            string userRole = LoginViewModel.GetUserRole(User.Identity.Name);

            IEnumerable<ProductBid> productBid;
            if (userRole == "Supplier")
            {
                productBid = db.ProductBid.Include(p => p.Bid).Include(p => p.Users).Where(x => x.Users.UserId == id).ToList();
                return PartialView(productBid);
            }

            productBid = db.ProductBid.Include(p => p.Bid).Include(p => p.Users).ToList();
            return PartialView(productBid);
        }

        public ActionResult Edit(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            ProductBid productBid = db.ProductBid.Include(p => p.Bid).Include(p => p.Users).FirstOrDefault(x => x.ProductBidId == id);
            if (productBid == null)
            {
                return HttpNotFound();
            }
            return PartialView(productBid);
        }

        [HttpPost]
        public ActionResult AcceptBid(int productBidId)
        {
            int userId = LoginViewModel.GetUserId(User.Identity.Name);

            try
            {
                // Ensure the user is authenticated
                if (!User.Identity.IsAuthenticated)
                {
                    return Json("User is not authenticated.");
                }

                // Use locking mechanism to prevent concurrent requests
                lock (acceptLock)
                {
                    // Retrieve the product bid
                    ProductBid pBid = db.ProductBid
                        .Include(u => u.Users)
                        .Include(b => b.Bid)
                        .FirstOrDefault(p => p.ProductBidId == productBidId);

                    if (pBid == null)
                    {
                        return Json("Bid not found.");
                    }

                    // Check if the bid has already been accepted by the current user
                    bool alreadyAccepted = db.AcceptedBids
                        .Any(x => x.EmployeeId == userId && x.ProductBidId == productBidId && x.SupplierId == pBid.SupplierId);

                    if (alreadyAccepted)
                    {
                        return Json("Bid already accepted by the current user.");
                    }


                    // Begin a database transaction
                    using (var transaction = db.Database.BeginTransaction())
                    {
                        try
                        {
                            // Update the bid status to "Closed"
                            pBid.Bid.BidStatus = "Closed";

                            // Update the status of related product bids
                            var relatedProductBids = db.ProductBid
                                .Where(pb => pb.ProductBidId == pBid.ProductBidId && pb.BidStatus == "Open")
                                .ToList();

                            foreach (var relatedBid in relatedProductBids)
                            {
                                relatedBid.BidStatus = "Closed";
                            }

                            // Create a new AcceptedBids record
                            AcceptedBids acceptedBid = new AcceptedBids()
                            {
                                AcceptDate = DateTime.Now,
                                ProductBidId = pBid.ProductBidId,
                                SupplierId = pBid.SupplierId,
                                EmployeeId = userId,
                            };

                            // Add the AcceptedBids record to the database
                            db.AcceptedBids.Add(acceptedBid);

                            // Save changes to the database
                            db.SaveChanges();

                            // Commit the transaction
                            transaction.Commit();

                            return Json("Bid accepted successfully.");
                        }
                        catch (Exception ex)
                        {
                            // Rollback the transaction in case of an error
                            transaction.Rollback();
                            return Json("An error occurred while accepting the bid. Please try again later.");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // Log the exception for debugging purposes
                // Handle unexpected errors gracefully
                return Json("An unexpected error occurred. Please try again later.");
            }
        }

        [HttpPost]
        public JsonResult Edit(ProductBid productBid)
        {
            if (ModelState.IsValid)
            {
                db.Entry(productBid).State = EntityState.Modified;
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
            ProductBid productBid = db.ProductBid.Find(id);
            if (productBid == null)
            {
                return HttpNotFound();
            }
            return PartialView(productBid);
        }

        [HttpPost, ActionName("Delete")]
        public JsonResult DeleteConfirmed(int id)
        {
            try
            {
                ProductBid productBid = db.ProductBid.Find(id);
                if (productBid == null)
                {
                    return Json(false, JsonRequestBehavior.AllowGet);
                }

                UserBids userBid = db.UserBids.FirstOrDefault(x => x.UserId == productBid.SupplierId && x.ProductBidId == productBid.BidId);
                if (userBid != null)
                {
                    db.UserBids.Remove(userBid);
                    db.SaveChanges();
                }

                db.ProductBid.Remove(productBid);
                db.SaveChanges();

                return Json(true, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(ex, JsonRequestBehavior.AllowGet);
            }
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
