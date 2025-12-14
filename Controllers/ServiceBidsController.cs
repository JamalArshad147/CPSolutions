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
    public class ServiceBidsController : Controller
    {
        private CPSDBEntities db = new CPSDBEntities();
        private static readonly object acceptLock = new object();

        // GET: ServiceBids
        public ActionResult Index()
        {
            int id = LoginViewModel.GetUserId(User.Identity.Name);
            Users user = db.Users.Find(id);

            IEnumerable<ServiceBid> serviceBids;
            if (user.Role == "Supplier")
            {
                serviceBids = db.ServiceBid.Include(p => p.Bid).Include(p => p.Users).Where(x => x.Users.UserId == id).ToList();
                return PartialView(serviceBids);
            }

            serviceBids = db.ServiceBid.Include(p => p.Bid).Include(p => p.Users).ToList();
            return PartialView(serviceBids);
        }


        public ActionResult Biddings(int id)
        {

            var sortedModel = db.ServiceBid
                .Include(p => p.Bid)
                .Include(p => p.Users)
                .Where(x => x.BidId == id)
                .OrderBy(m => m.BidAmount)
                .ThenBy(m => m.DeliveryTime)
                .ToList();

            return PartialView(sortedModel);
        }

        [HttpPost]
        public ActionResult AcceptBid(int serviceBidId)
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
                    ServiceBid sBid = db.ServiceBid
                        .Include(u => u.Users)
                        .Include(b => b.Bid)
                        .FirstOrDefault(p => p.ServiceBidId == serviceBidId);

                    if (sBid == null)
                    {
                        return Json("Bid not found.");
                    }

                    // Check if the bid has already been accepted by the current user
                    bool alreadyAccepted = db.ServiceAcceptedBids
                        .Any(x => x.EmployeeId == userId && x.ServiceBidId == serviceBidId && x.SupplierId == sBid.SupplierId);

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
                            sBid.Bid.BidStatus = "Closed";

                            // Update the status of related product bids
                            var relatedServiceBids = db.ServiceBid
                                .Where(pb => pb.ServiceBidId == sBid.ServiceBidId && pb.BidStatus == "Open")
                                .ToList();

                            foreach (var relatedBid in relatedServiceBids)
                            {
                                relatedBid.BidStatus = "Closed";
                            }

                            // Create a new ServiceAcceptedBids record
                            ServiceAcceptedBids acceptedBid = new ServiceAcceptedBids()
                            {
                                AcceptDate = DateTime.Now,
                                ServiceBidId = sBid.ServiceBidId,
                                SupplierId = sBid.SupplierId,
                                EmployeeId = userId,
                            };

                            // Add the ServiceAcceptedBids record to the database
                            db.ServiceAcceptedBids.Add(acceptedBid);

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

        // GET: ServiceBids/Create
        public ActionResult Create()
        {
            ViewBag.ServiceBidId = new SelectList(db.Bid, "BidId", "BidStatus");
            ViewBag.SupplierId = new SelectList(db.Users, "UserId", "Status");
            return View();
        }



        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(ServiceBid serviceBid)
        {
            if (ModelState.IsValid)
            {
                db.ServiceBid.Add(serviceBid);
                db.SaveChanges();
                return RedirectToAction("Index");
            }

            ViewBag.ServiceBidId = new SelectList(db.Bid, "BidId", "BidStatus", serviceBid.ServiceBidId);
            ViewBag.SupplierId = new SelectList(db.Users, "UserId", "Status", serviceBid.SupplierId);
            return View(serviceBid);
        }

        // GET: ServiceBids/Edit/5
        public ActionResult Edit(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            ServiceBid serviceBid = db.ServiceBid.Find(id);
            if (serviceBid == null)
            {
                return HttpNotFound();
            }
            ViewBag.ServiceBidId = new SelectList(db.Bid, "BidId", "BidStatus", serviceBid.ServiceBidId);
            ViewBag.SupplierId = new SelectList(db.Users, "UserId", "Status", serviceBid.SupplierId);
            return View(serviceBid);
        }

        // POST: ServiceBids/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to, for 
        // more details see https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "ServiceBidId,SupplierId,BidAmount,BidStatus,DeliveryTime,Description")] ServiceBid serviceBid)
        {
            if (ModelState.IsValid)
            {
                db.Entry(serviceBid).State = EntityState.Modified;
                db.SaveChanges();
                return RedirectToAction("Index");
            }
            ViewBag.ServiceBidId = new SelectList(db.Bid, "BidId", "BidStatus", serviceBid.ServiceBidId);
            ViewBag.SupplierId = new SelectList(db.Users, "UserId", "Status", serviceBid.SupplierId);
            return View(serviceBid);
        }

        // GET: ServiceBids/Delete/5
        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            ServiceBid serviceBid = db.ServiceBid.Find(id);
            if (serviceBid == null)
            {
                return HttpNotFound();
            }
            return View(serviceBid);
        }

        // POST: ServiceBids/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            ServiceBid serviceBid = db.ServiceBid.Find(id);
            db.ServiceBid.Remove(serviceBid);
            db.SaveChanges();
            return RedirectToAction("Index");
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
