using CPSolutions.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;

namespace CPSolutions.Controllers
{
    public class AcceptedBidsController : Controller
    {
        private readonly CPSDBEntities db = new CPSDBEntities();

        // GET: AcceptedBids
        public ActionResult Index()
        {
            string userRole = LoginViewModel.GetUserRole(User.Identity.Name);
            int userId = LoginViewModel.GetUserId(User.Identity.Name);
            List<AcceptedBids> bids;
            if (userRole == "Employee")
            {

                bids = db.AcceptedBids.Include(b => b.ProductBid).Include(a => a.Users).Include(a => a.Users1).Where(b => b.EmployeeId == userId).ToList();
                return PartialView(bids);
            }

            bids = db.AcceptedBids.Include(b => b.ProductBid).Include(a => a.Users).Include(a => a.Users1).ToList();
            return PartialView(bids);
        }

        // GET: AcceptedBids/Create
        public ActionResult Create()
        {
            return PartialView();
        }


        // POST: AcceptedBids/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult Create(int productBidId)
        {
            ProductBid pBid = db.ProductBid.Find(productBidId);
            if (pBid == null)
            {
                return Json(false, JsonRequestBehavior.AllowGet);
            }
            pBid.BidStatus = "Closed";

            AcceptedBids acceptedBid = new AcceptedBids()
            {
                AcceptDate = DateTime.Now,
                ProductBidId = pBid.ProductBidId,
                SupplierId = pBid.SupplierId,
                EmployeeId = pBid.Users.UserId,
            };

            if (ModelState.IsValid)
            {
                db.AcceptedBids.Add(acceptedBid);
                db.SaveChanges();
                return Json(false, JsonRequestBehavior.AllowGet);
            }
            return Json(true, JsonRequestBehavior.AllowGet);
        }


        // GET: AcceptedBids/Delete/5
        public ActionResult Delete(int? id)
        {
            var bid = db.AcceptedBids.Include(u => u.Users).Include(u => u.Users1).Include(u => u.ProductBid).FirstOrDefault(x => x.Id == id);

            return PartialView(bid);
        }

        // POST: AcceptedBids/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public JsonResult DeleteConfirmed(int id)
        {

            AcceptedBids acceptedBid = db.AcceptedBids.Include(u => u.Users).Include(u => u.Users1).Include(u => u.ProductBid).FirstOrDefault(x => x.Id == id);
            ProductBid productBid = db.ProductBid.Include(x => x.Bid).Include(u => u.Users).FirstOrDefault(x => x.ProductBidId == acceptedBid.ProductBidId);
            var contractGeneratead = db.Contract.FirstOrDefault(x => x.ProductBidId == acceptedBid.ProductBidId);
            if (contractGeneratead != null)
            {
                return Json("Contract has Already been sent!", JsonRequestBehavior.AllowGet);
            }

            List<ProductBid> list = db.ProductBid.Include(u => u.Users).Include(u => u.Bid).Where(x => x.BidId == productBid.BidId).ToList();
            Bid bid = db.Bid.Find(productBid.BidId);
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

            db.AcceptedBids.Remove(acceptedBid);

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
