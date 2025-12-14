using CPSolutions.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Net;
using System.Web.Mvc;

namespace CPSolutions.Controllers
{
    public class ServiceInvoicesController : Controller
    {
        private CPSDBEntities db = new CPSDBEntities();

        // GET: ServiceInvoices
        public PartialViewResult Index()
        {
            int id = LoginViewModel.GetUserId(User.Identity.Name);
            Users user = db.Users.Find(id);

            IEnumerable<ServiceInvoice> ServiceInvoices;
            if (user.Role == "Supplier")
            {
                ServiceInvoices = db.ServiceInvoice.Include(p => p.ServiceContract).Where(x => x.ServiceContract.SupplierId == id).ToList();
                return PartialView(ServiceInvoices);
            }
            else if (user.Role == "Employee")
            {
                ServiceInvoices = db.ServiceInvoice.Include(p => p.ServiceContract).Where(x => x.ServiceContract.EmployeeId == id).ToList();
                return PartialView(ServiceInvoices);
            }

            ServiceInvoices = db.ServiceInvoice.Include(p => p.ServiceContract).ToList();
            return PartialView(ServiceInvoices);
        }

        // GET: ServiceInvoices/Details/5
        public ActionResult Details(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            ServiceInvoice ServiceInvoice = db.ServiceInvoice.Find(id);
            if (ServiceInvoice == null)
            {
                return HttpNotFound();
            }
            return PartialView(ServiceInvoice);
        }
        public ActionResult PaymentRecieved(int id)
        {
            var ServiceInvoice = db.ServiceInvoice.Find(id);
            var ServiceContract = db.ServiceContract.Find(ServiceInvoice.ContractId);

            if (ServiceInvoice != null && ServiceContract != null)
            {
                ServiceInvoice.Status = "Payment Recieved";
                ServiceContract.Status = "Finished";
            }

            if (ModelState.IsValid)
            {
                db.Entry(ServiceInvoice).State = EntityState.Modified;
                db.SaveChanges();
                return RedirectToAction("Index");
            }
            return RedirectToAction("Index");
        }

        public ActionResult PaymentSent(int id)
        {
            var ServiceInvoice = db.ServiceInvoice.Find(id);

            if (ServiceInvoice != null)
            {
                ServiceInvoice.Status = "Payment Sent";
            }

            if (ModelState.IsValid)
            {
                db.Entry(ServiceInvoice).State = EntityState.Modified;
                db.SaveChanges();
                return RedirectToAction("Index");
            }
            return RedirectToAction("Index");
        }

        public FileResult DownloadInvoice(int id)
        {
            var ServiceInvoice = db.ServiceInvoice.Find(id);

            string path = Server.MapPath(ServiceInvoice.FilePath);
            string fileName = Path.GetFileName(ServiceInvoice.FileName);
            string fullPath = Path.Combine(path, fileName);

            return File(fullPath, ServiceInvoice.FileContentType, "ServiceInvoice.pdf");
        }

        [HttpPost]
        public ActionResult CreateInvoice(InvoiceFile InvoiceFile)
        {
            if (InvoiceFile.file == null)
            {

                return Json("Attach an Invoice first!", JsonRequestBehavior.AllowGet);
            }

            // Check if a ServiceContract exists for the provided ID
            var ServiceContract = db.ServiceContract.Find(InvoiceFile.id);
            if (ServiceContract == null)
            {
                return Json("Contract not found!", JsonRequestBehavior.AllowGet);
            }

            // Check for existing ServiceInvoice (optional)
            var existingServiceInvoice = db.ServiceInvoice.FirstOrDefault(i => i.ContractId == InvoiceFile.id);
            if (existingServiceInvoice != null)
            {
                return Json("Invoice already exists!", JsonRequestBehavior.AllowGet);
            }

            string path = Server.MapPath("~/App_Data/Files");
            string fileName = Path.GetFileName(InvoiceFile.file.FileName);
            string fullPath = Path.Combine(path, fileName);

            ServiceContract.Status = "ServiceInvoice Sent";

            // Create a new ServiceInvoice
            var ServiceInvoice = new ServiceInvoice()
            {
                ContractId = InvoiceFile.id,
                CreatedAt = DateTime.Now.Date,
                Status = "Pending",
                FilePath = "~/App_Data/Files",
                FileContentType = InvoiceFile.file.ContentType,
                FileName = fileName,
            };

            try
            {
                db.ServiceInvoice.Add(ServiceInvoice);
                db.SaveChanges();
                InvoiceFile.file.SaveAs(fullPath);

                return Json("Invoice Sent!", JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json("An error occurred!", JsonRequestBehavior.AllowGet);
            }

        }


        // GET: ServiceInvoices/Create
        public ActionResult Create(int ContractId)
        {
            Models.ServiceContract ServiceContract = db.ServiceContract.Find(ContractId);
            if (ServiceContract == null)
            {
                return Json("Already Sent!", JsonRequestBehavior.AllowGet);
            }

            ServiceInvoice ServiceInvoice = new ServiceInvoice()
            {
                ContractId = ContractId,
                CreatedAt = DateTime.Now.Date,
                Status = "Pending",
            };

            db.ServiceInvoice.Add(ServiceInvoice);
            db.SaveChanges();

            return RedirectToAction("Index");
        }


        // GET: ServiceInvoices/Delete/5
        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            ServiceInvoice ServiceInvoice = db.ServiceInvoice.Find(id);
            if (ServiceInvoice == null)
            {
                return HttpNotFound();
            }
            return PartialView("_Delete", ServiceInvoice);
        }

        // POST: ServiceInvoices/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public JsonResult DeleteConfirmed(int id)
        {
            ServiceInvoice ServiceInvoice = db.ServiceInvoice.Find(id);

            if (ServiceInvoice == null)
            {
                return Json("Deleted Successfully!", JsonRequestBehavior.AllowGet);
            }

            var ServiceContract = db.ServiceContract.Find(ServiceInvoice.ContractId);
            if (ServiceContract == null)
            {
                return Json("ServiceContract not found!", JsonRequestBehavior.AllowGet);
            }
            ServiceContract.Status = "ServiceInvoice Pending";

            db.ServiceInvoice.Remove(ServiceInvoice);
            db.SaveChanges();
            return Json("Deleted Successfully!", JsonRequestBehavior.AllowGet);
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
