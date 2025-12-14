using CPSolutions.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;

namespace CPSolutions.Controllers
{
    public class ServiceContractsController : Controller
    {
        private CPSDBEntities db = new CPSDBEntities();

        // GET: Contracts
        public ActionResult Index()
        {
            int id = LoginViewModel.GetUserId(User.Identity.Name);
            Users user = db.Users.Find(id);

            IEnumerable<ServiceContract> contracts;
            if (user.Role == "Supplier")
            {
                contracts = db.ServiceContract.Include(p => p.ServiceBid).Include(p => p.Users).Include(p => p.Users1).Where(x => x.SupplierId == id).ToList();
                return PartialView(contracts);
            }
            else if (user.Role == "Employee")
            {
                contracts = db.ServiceContract.Include(p => p.ServiceBid).Include(p => p.Users).Include(p => p.Users1).Where(x => x.EmployeeId == id).ToList();
                return PartialView(contracts);
            }

            contracts = db.ServiceContract.Include(p => p.ServiceBid).Include(p => p.Users).Include(p => p.Users1).ToList();
            return PartialView(contracts);
        }



        // Contract Templates are added here
        [HttpPost]
        public JsonResult AddContract(HttpPostedFileBase file)
        {
            if (file == null)
            {
                return Json("File is not sent properly!", JsonRequestBehavior.AllowGet);
            }
            string path = Server.MapPath("~/Views/ServiceContracts/");
            string fileName = Path.GetFileName(file.FileName);
            if (!fileName.Contains(".cshtml"))
            {
                return Json("File extension should be .cshtml!", JsonRequestBehavior.AllowGet);
            }

            int numberOfTemplates = db.ServiceContractTemplates.Count();
            string name = $"_Contract{numberOfTemplates + 1}";
            string customName = $"_Contract{numberOfTemplates + 1}{Path.GetExtension(fileName)}";

            string fullPath = Path.Combine(path, customName);
            file.SaveAs(fullPath);

            ServiceContractTemplates contractTemplate = new ServiceContractTemplates()
            {
                Address = name,
                Status = "Not Active",
            };
            db.ServiceContractTemplates.Add(contractTemplate);
            db.SaveChanges();

            return Json("File is uploaded, please reload the page!", JsonRequestBehavior.AllowGet);
        }

        public ActionResult RejectContract(int id)
        {
            ServiceContract ServiceContract = db.ServiceContract.FirstOrDefault(x => x.ContractId == id);

            if (ModelState.IsValid && ServiceContract != null)
            {
                ServiceContract.Status = "Rejected";
                db.Entry(ServiceContract).State = EntityState.Modified;
                db.SaveChanges();
                return RedirectToAction("Index");
            }

            return RedirectToAction("Index");
        }

        public ActionResult ContractAccepted(int id)
        {
            ServiceContract ServiceContract = db.ServiceContract.FirstOrDefault(x => x.ContractId == id);

            if (ModelState.IsValid && ServiceContract != null)
            {
                ServiceContract.Status = "Active";
                db.Entry(ServiceContract).State = EntityState.Modified;
                db.SaveChanges();
                return RedirectToAction("Index");
            }

            return RedirectToAction("Details", id);
        }

        public ActionResult ContractCompleted(int id)
        {
            ServiceContract ServiceContract = db.ServiceContract.FirstOrDefault(x => x.ContractId == id);

            if (ModelState.IsValid && ServiceContract != null)
            {
                ServiceContract.Status = "Invoice Pending";
                db.Entry(ServiceContract).State = EntityState.Modified;
                db.SaveChanges();
                return RedirectToAction("Index");
            }

            return RedirectToAction("Details", id);
        }

        public ActionResult SetTemplate()
        {
            var templates = db.ServiceContractTemplates.ToList();
            return PartialView("ManageTemplates", templates);
        }


        [HttpPost]
        public ActionResult SetTemplate(string selectedTemplate)
        {
            // Update the status of the selected template to "Active"
            var selectedContractTemplate = db.ServiceContractTemplates.FirstOrDefault(x => x.Address == selectedTemplate);
            if (selectedContractTemplate != null)
            {
                selectedContractTemplate.Status = "Active";
            }

            // Set the status of other templates to "Not Active"
            var otherContracts = db.ServiceContractTemplates.Where(x => x.Address != selectedTemplate);
            foreach (var ServiceContract in otherContracts)
            {
                ServiceContract.Status = "Not Active";
            }

            // Save changes to the database
            db.SaveChanges();

            var contract1 = db.ServiceContract.Include(c => c.Users).Include(c => c.Users1).First();

            ViewBag.Dummy = true;

            // Return the PartialView of the selected template
            return PartialView(selectedTemplate, contract1);
        }


        // GET: Contracts/Details/5
        public ActionResult Details(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            ServiceContract ServiceContract = db.ServiceContract.Include(x => x.ServiceBid).FirstOrDefault(x => x.ContractId == id);
            if (ServiceContract == null)
            {
                return HttpNotFound();
            }

            var mycontract = db.ServiceContractTemplates.FirstOrDefault(x => x.Status == "Active");
            string contractNumber;
            if (mycontract != null)
            {

                contractNumber = mycontract.Address;
            }
            else
            {
                contractNumber = "_Contract1";
            }
            ViewBag.Dummy = false;
            return PartialView(contractNumber, ServiceContract);
        }

        // GET: Contracts/Create
        public ActionResult Create(int id)
        {
            ServiceAcceptedBids ServiceAcceptedBid = db.ServiceAcceptedBids.Include(a => a.ServiceBid).Include(a => a.Users).Include(a => a.Users1).FirstOrDefault(x => x.Id == id);
            if (ServiceAcceptedBid == null)
            {
                return Json("Not Accepted bid found!", JsonRequestBehavior.AllowGet);
            }

            ServiceContract contract1 = db.ServiceContract
                .FirstOrDefault(x => x.EmployeeId == ServiceAcceptedBid.EmployeeId && x.SupplierId == ServiceAcceptedBid.SupplierId && x.ServiceBidId == ServiceAcceptedBid.ServiceBidId);
            if (contract1 != null)
            {
                return Json("Contract already Sent!", JsonRequestBehavior.AllowGet);
            }

            ServiceContract ServiceContract = new ServiceContract()
            {
                EmployeeId = ServiceAcceptedBid.EmployeeId,
                SupplierId = ServiceAcceptedBid.SupplierId,
                ServiceBidId = ServiceAcceptedBid.ServiceBidId,
                ContractDetails = ServiceAcceptedBid.ServiceBid.Description,
                Price = ServiceAcceptedBid.ServiceBid.BidAmount,
                Status = "Pending",
                CreatedAt = DateTime.Now.Date,
            };

            db.ServiceContract.Add(ServiceContract);
            db.SaveChanges();

            return Json("Contract sent!", JsonRequestBehavior.AllowGet);
        }

        // GET: Contracts/Delete/5
        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            ServiceContract ServiceContract = db.ServiceContract.Include(x => x.Users).Include(x => x.Users1).Include(x => x.ServiceBid).FirstOrDefault(x => x.ContractId == id);
            if (ServiceContract == null)
            {
                return HttpNotFound();
            }
            return PartialView(ServiceContract);
        }

        // POST: Contracts/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public JsonResult DeleteConfirmed(int id)
        {

            var invoiceGeneratead = db.Invoice.FirstOrDefault(x => x.ContractId == id);
            if (invoiceGeneratead != null)
            {
                return Json("Invoice has already been sent!", JsonRequestBehavior.AllowGet);
            }

            ServiceContract ServiceContract = db.ServiceContract.Find(id);
            db.ServiceContract.Remove(ServiceContract);
            db.SaveChanges();
            return Json("ServiceContract deleted successfully!", JsonRequestBehavior.AllowGet);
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
