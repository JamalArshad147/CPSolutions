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
    public class InvoicesController : Controller
    {
        private CPSDBEntities db = new CPSDBEntities();

        // GET: Invoices
        public PartialViewResult Index()
        {
            int id = LoginViewModel.GetUserId(User.Identity.Name);
            Users user = db.Users.Find(id);

            IEnumerable<Invoice> invoices;
            if (user.Role == "Supplier")
            {
                invoices = db.Invoice.Include(p => p.Contract).Where(x => x.Contract.SupplierId == id).ToList();
                return PartialView(invoices);
            }
            else if (user.Role == "Employee")
            {
                invoices = db.Invoice.Include(p => p.Contract).Where(x => x.Contract.EmployeeId == id).ToList();
                return PartialView(invoices);
            }

            invoices = db.Invoice.Include(p => p.Contract).ToList();
            return PartialView(invoices);
        }

        // GET: Invoices/Details/5
        public ActionResult Details(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Invoice invoice = db.Invoice.Find(id);
            if (invoice == null)
            {
                return HttpNotFound();
            }
            return PartialView(invoice);
        }
        public ActionResult PaymentRecieved(int id)
        {
            var invoice = db.Invoice.Find(id);
            var contract = db.Contract.Find(invoice.ContractId);

            if (invoice != null && contract != null)
            {
                invoice.Status = "Payment Recieved";
                contract.Status = "Finished";
            }

            if (ModelState.IsValid)
            {
                db.Entry(invoice).State = EntityState.Modified;
                db.SaveChanges();
                return RedirectToAction("Index");
            }
            return RedirectToAction("Index");
        }

        public ActionResult PaymentSent(int id)
        {
            var invoice = db.Invoice.Find(id);

            if (invoice != null)
            {
                invoice.Status = "Payment Sent";
            }

            if (ModelState.IsValid)
            {
                db.Entry(invoice).State = EntityState.Modified;
                db.SaveChanges();
                return RedirectToAction("Index");
            }
            return RedirectToAction("Index");
        }

        public FileResult DownloadInvoice(int id)
        {
            var invoice = db.Invoice.Find(id);

            string path = Server.MapPath(invoice.FilePath);
            string fileName = Path.GetFileName(invoice.FileName);
            string fullPath = Path.Combine(path, fileName);

            return File(fullPath, invoice.FileContentType, "Invoice.pdf");
        }

        public ActionResult CreateInvoice(InvoiceFile invoiceFile)
        {
            if (invoiceFile.file == null)
            {

                return Json("Attach an Invoice first!", JsonRequestBehavior.AllowGet);
            }

            // Check if a contract exists for the provided ID
            var contract = db.Contract.Find(invoiceFile.id);
            if (contract == null)
            {
                return Json("Contract not found!", JsonRequestBehavior.AllowGet);
            }

            // Check for existing invoice (optional)
            var existingInvoice = db.Invoice.Where(i => i.ContractId == invoiceFile.id).FirstOrDefault();
            if (existingInvoice != null)
            {
                return Json("Invoice already exists!", JsonRequestBehavior.AllowGet);
            }

            string path = Server.MapPath("~/App_Data/Files");
            string fileName = Path.GetFileName(invoiceFile.file.FileName);
            string fullPath = Path.Combine(path, fileName);

            contract.Status = "Invoice Sent";

            // Create a new invoicex
            var invoice = new Invoice()
            {
                ContractId = invoiceFile.id,
                CreatedAt = DateTime.Now.Date,
                Status = "Pending",
                FilePath = "~/App_Data/Files",
                FileContentType = invoiceFile.file.ContentType,
                FileName = fileName,
            };

            try
            {
                db.Invoice.Add(invoice);
                db.SaveChanges();
                invoiceFile.file.SaveAs(fullPath);

                return Json("Invoice Sent!", JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json("An error occurred!", JsonRequestBehavior.AllowGet);
            }

        }


        // GET: Invoices/Create
        public ActionResult Create(int ContractId)
        {
            Models.Contract contract = db.Contract.Find(ContractId);
            if (contract == null)
            {
                return Json("Already Sent!", JsonRequestBehavior.AllowGet);
            }

            Invoice invoice = new Invoice()
            {
                ContractId = ContractId,
                CreatedAt = DateTime.Now.Date,
                Status = "Pending",
            };

            db.Invoice.Add(invoice);
            db.SaveChanges();

            return RedirectToAction("Index");
        }


        // GET: Invoices/Delete/5
        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Invoice invoice = db.Invoice.Find(id);
            if (invoice == null)
            {
                return HttpNotFound();
            }
            return PartialView("_Delete", invoice);
        }

        // POST: Invoices/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public JsonResult DeleteConfirmed(int id)
        {
            Invoice invoice = db.Invoice.Find(id);

            if (invoice == null)
            {
                return Json("Deleted Successfully!", JsonRequestBehavior.AllowGet);
            }

            var contract = db.Contract.Find(invoice.ContractId);
            if (contract == null)
            {
                return Json("Contract not found!", JsonRequestBehavior.AllowGet);
            }
            contract.Status = "Invoice Pending";

            db.Invoice.Remove(invoice);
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
