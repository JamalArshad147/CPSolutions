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
    public class ServicesController : Controller
    {
        private CPSDBEntities db = new CPSDBEntities();

        // GET: Services
        public ActionResult Index()
        {
            int id = LoginViewModel.GetUserId(User.Identity.Name);
            string userRole = LoginViewModel.GetUserRole(User.Identity.Name);

            IEnumerable<Service> services;
            if (userRole == "Supplier")
            {
                services = db.Service.Include(p => p.Users).Where(x => x.SupplierId == id).ToList();
                return PartialView("_Index", services);
            }

            services = db.Service.Include(p => p.Users).ToList();
            return PartialView("_Index", services);
        }

        [HttpPost]
        public JsonResult SendContract(int serviceId)
        {
            var service = db.Service.Include(p => p.Users).FirstOrDefault(p => p.ServiceId == serviceId);

            if (service == null)
            {
                return Json("Product not Found!", JsonRequestBehavior.AllowGet);
            }

            ServiceContract contract = new ServiceContract()
            {
                EmployeeId = LoginViewModel.GetUserId(User.Identity.Name),
                SupplierId = service.SupplierId,
                ContractDetails = service.Description,
                ServiceBidId = null,
                Price = service.Price,
                Status = "Pending",
                CreatedAt = DateTime.Now.Date,
            };

            db.ServiceContract.Add(contract);

            try
            {
                db.SaveChanges();
                return Json("Contract Sent!", JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json("Error sending contract!", JsonRequestBehavior.AllowGet);
            }
        }


        // GET: Services/Create
        public ActionResult Create()
        {
            ViewBag.SupplierId = new SelectList(db.Users, "UserId", "Status");
            return PartialView("_Create");
        }

        // POST: Services/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(Service service)
        {
            if (ModelState.IsValid)
            {
                db.Service.Add(service);
                db.SaveChanges();
                return Json(true, JsonRequestBehavior.AllowGet);
            }

            return Json(false, JsonRequestBehavior.AllowGet);
        }

        // GET: Services/Edit/5
        public ActionResult Edit(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Service service = db.Service.Find(id);
            if (service == null)
            {
                return HttpNotFound();
            }
            ViewBag.SupplierId = new SelectList(db.Users, "UserId", "Status", service.SupplierId);
            return PartialView("_Edit", service);
        }

        // POST: Services/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(Service service)
        {
            if (ModelState.IsValid)
            {
                db.Entry(service).State = EntityState.Modified;
                db.SaveChanges();
                return Json("Updated successfully!", JsonRequestBehavior.AllowGet);
            }
            return Json("Not updated!", JsonRequestBehavior.AllowGet);
        }

        // GET: Services/Delete/5
        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Service service = db.Service.Find(id);
            if (service == null)
            {
                return HttpNotFound();
            }
            return PartialView("_Delete", service);
        }

        // POST: Services/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            Service service = db.Service.Find(id);
            if (ModelState.IsValid)
            {
                db.Service.Remove(service);
                db.SaveChanges();
                return Json("Deleted successfully!", JsonRequestBehavior.AllowGet);
            }
            return Json("Not Deleted!", JsonRequestBehavior.AllowGet);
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
