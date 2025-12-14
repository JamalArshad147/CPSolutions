using CPSolutions.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;

namespace CPSolutions.Controllers
{
    public class ServiceAcceptedBidsController : Controller
    {
        private CPSDBEntities db = new CPSDBEntities();

        // GET: ServiceeAcceptedBids
        public ActionResult Index()
        {
            string userRole = LoginViewModel.GetUserRole(User.Identity.Name);
            int userId = LoginViewModel.GetUserId(User.Identity.Name);
            List<ServiceAcceptedBids> bids;
            if (userRole == "Employee")
            {

                bids = db.ServiceAcceptedBids.Include(b => b.ServiceBid).Include(a => a.Users).Include(a => a.Users1).Where(b => b.EmployeeId == userId).ToList();
                return PartialView(bids);
            }

            bids = db.ServiceAcceptedBids.Include(b => b.ServiceBid).Include(a => a.Users).Include(a => a.Users1).ToList();
            return PartialView(bids);
        }

        // GET: ServiceAcceptedBids/Create
        public ActionResult Create()
        {
            return PartialView();
        }


        // POST: ServiceAcceptedBids/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult Create(int ServiceBidId)
        {
            ServiceBid pBid = db.ServiceBid.Find(ServiceBidId);
            if (pBid == null)
            {
                return Json(false, JsonRequestBehavior.AllowGet);
            }
            pBid.BidStatus = "Closed";

            ServiceAcceptedBids ServiceAcceptedBid = new ServiceAcceptedBids()
            {
                AcceptDate = DateTime.Now,
                ServiceBidId = pBid.ServiceBidId,
                SupplierId = pBid.SupplierId,
                EmployeeId = pBid.Users.UserId,
            };

            if (ModelState.IsValid)
            {
                db.ServiceAcceptedBids.Add(ServiceAcceptedBid);
                db.SaveChanges();
                return Json(false, JsonRequestBehavior.AllowGet);
            }
            return Json(true, JsonRequestBehavior.AllowGet);
        }


        // GET: ServiceAcceptedBids/Delete/5
        public ActionResult Delete(int? id)
        {
            var bid = db.ServiceAcceptedBids.Include(u => u.Users).Include(u => u.Users1).Include(u => u.ServiceBid).FirstOrDefault(x => x.Id == id);

            return PartialView(bid);
        }

        // POST: ServiceAcceptedBids/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public JsonResult DeleteConfirmed(int id)
        {

            ServiceAcceptedBids ServiceAcceptedBid = db.ServiceAcceptedBids.Include(u => u.Users).Include(u => u.Users1).Include(u => u.ServiceBid).FirstOrDefault(x => x.Id == id);
            ServiceBid ServiceBid = db.ServiceBid.Include(x => x.Bid).Include(u => u.Users).FirstOrDefault(x => x.ServiceBidId == ServiceAcceptedBid.ServiceBidId);
            var contractGeneratead = db.ServiceContract.FirstOrDefault(x => x.ServiceBidId == ServiceAcceptedBid.ServiceBidId);
            if (contractGeneratead != null)
            {
                return Json("ServiceContract has been sent!", JsonRequestBehavior.AllowGet);
            }

            List<ServiceBid> list = db.ServiceBid.Include(u => u.Users).Include(u => u.Bid).Where(x => x.BidId == ServiceBid.BidId).ToList();
            Bid bid = db.Bid.Find(ServiceBid.BidId);
            bid.BidStatus = "Open";
            db.SaveChanges();

            foreach (var item in list)
            {
                if (item.BidStatus == "Closed")
                {
                    item.BidStatus = "Open";
                }
            }
            db.SaveChanges();

            db.ServiceAcceptedBids.Remove(ServiceAcceptedBid);

            db.SaveChanges();
            return Json("Accpted bid Removed Successfully!", JsonRequestBehavior.AllowGet);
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
