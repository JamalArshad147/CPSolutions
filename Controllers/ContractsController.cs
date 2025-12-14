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
using Contract = CPSolutions.Models.Contract;

namespace CPSolutions.Controllers
{
    public class ContractsController : Controller
    {
        private CPSDBEntities db = new CPSDBEntities();

        // GET: Contracts
        public ActionResult Index()
        {
            int id = LoginViewModel.GetUserId(User.Identity.Name);
            Users user = db.Users.Find(id);

            List<Contract> contracts;
            if (user.Role == "Supplier")
            {
                contracts = db.Contract.Include(p => p.Users).Include(p => p.Users1).Where(x => x.SupplierId == id).ToList();
                return PartialView(contracts);
            }
            else if (user.Role == "Employee")
            {
                contracts = db.Contract.Include(p => p.Users).Include(p => p.Users1).Where(x => x.EmployeeId == id).ToList();

                return PartialView(contracts);
            }
            else
            {

                contracts = db.Contract.Include(p => p.Users).Include(p => p.Users1).ToList();
                return PartialView(contracts);
            }

        }

        // Contract Templates are added here
        [HttpPost]
        public JsonResult AddContract(HttpPostedFileBase file)
        {
            if (file == null)
            {
                return Json("File is not sent properly!", JsonRequestBehavior.AllowGet);
            }

            string path = Server.MapPath("~/Views/Contracts/");
            string fileName = Path.GetFileName(file.FileName);
            if (!fileName.Contains(".cshtml"))
            {
                return Json("File extension should be .cshtml!", JsonRequestBehavior.AllowGet);
            }

            int numberOfTemplates = db.ContractTemplates.Count();
            string name = $"_Contract{numberOfTemplates + 1}";
            string customName = $"_Contract{numberOfTemplates + 1}{Path.GetExtension(fileName)}";

            string fullPath = Path.Combine(path, customName);
            file.SaveAs(fullPath);

            ContractTemplates contractTemplate = new ContractTemplates()
            {
                Address = name,
                Status = "Not Active",
            };
            db.ContractTemplates.Add(contractTemplate);
            db.SaveChanges();

            return Json("File is uploaded, please reload the page!", JsonRequestBehavior.AllowGet);
        }

        public ActionResult RejectContract(int id)
        {
            Contract contract = db.Contract.FirstOrDefault(x => x.ContractId == id);

            if (ModelState.IsValid && contract != null)
            {
                contract.Status = "Rejected";
                db.Entry(contract).State = EntityState.Modified;
                db.SaveChanges();
                return RedirectToAction("Index");
            }

            return RedirectToAction("Index");
        }

        public ActionResult ContractAccepted(int id)
        {
            Contract contract = db.Contract.FirstOrDefault(x => x.ContractId == id);

            if (ModelState.IsValid && contract != null)
            {
                contract.Status = "Active";
                db.Entry(contract).State = EntityState.Modified;
                db.SaveChanges();
                return RedirectToAction("Index");
            }

            return RedirectToAction("Details", id);
        }
        public ActionResult ContractCompleted(int id)
        {
            Contract contract = db.Contract.FirstOrDefault(x => x.ContractId == id);

            if (ModelState.IsValid && contract != null)
            {
                contract.Status = "Invoice Pending";
                db.Entry(contract).State = EntityState.Modified;
                db.SaveChanges();
                return RedirectToAction("Index");
            }

            return RedirectToAction("Details", id);
        }


        public ActionResult SetTemplate()
        {
            var templates = db.ContractTemplates.ToList();
            return PartialView("ManageTemplates", templates);
        }


        [HttpPost]
        public ActionResult SetTemplate(string selectedTemplate)
        {
            // Update the status of the selected template to "Active"
            var selectedContractTemplate = db.ContractTemplates.FirstOrDefault(x => x.Address == selectedTemplate);
            if (selectedContractTemplate != null)
            {
                selectedContractTemplate.Status = "Active";
            }

            // Set the status of other templates to "Not Active"
            var otherContracts = db.ContractTemplates.Where(x => x.Address != selectedTemplate);
            foreach (var contract in otherContracts)
            {
                contract.Status = "Not Active";
            }

            // Save changes to the database
            db.SaveChanges();

            var contract1 = db.Contract.Include(c => c.Users).Include(c => c.Users1).First();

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
            Contract contract = db.Contract.Include(x => x.ProductBid).FirstOrDefault(x => x.ContractId == id);
            if (contract == null)
            {
                return HttpNotFound();
            }

            var mycontract = db.ContractTemplates.FirstOrDefault(x => x.Status == "Active");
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
            return PartialView(contractNumber, contract);
        }

        // GET: Contracts/Create
        public ActionResult Create(int id)
        {
            AcceptedBids acceptedBid = db.AcceptedBids.Include(a => a.ProductBid).Include(a => a.Users).Include(a => a.Users1).FirstOrDefault(x => x.Id == id);
            if (acceptedBid == null)
            {
                return Json("Not Accepted bid found!", JsonRequestBehavior.AllowGet);
            }

            Contract contract1 = db.Contract
                .FirstOrDefault(x => x.EmployeeId == acceptedBid.EmployeeId && x.SupplierId == acceptedBid.SupplierId && x.ProductBidId == acceptedBid.ProductBidId);
            if (contract1 != null)
            {

                return Json("Contract already sent!", JsonRequestBehavior.AllowGet);
            }

            Contract contract = new Contract()
            {
                EmployeeId = acceptedBid.EmployeeId,
                SupplierId = acceptedBid.SupplierId,
                ProductBidId = acceptedBid.ProductBidId,
                ContractDetails = acceptedBid.ProductBid.Description,
                Price = acceptedBid.ProductBid.BidAmount,
                Status = "Pending",
                CreatedAt = DateTime.Now.Date,
            };

            db.Contract.Add(contract);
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
            Contract contract = db.Contract.Include(x => x.Users).Include(x => x.Users1).Include(x => x.ProductBid).FirstOrDefault(x => x.ContractId == id);
            if (contract == null)
            {
                return HttpNotFound();
            }
            return PartialView(contract);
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

            Contract contract = db.Contract.Find(id);
            db.Contract.Remove(contract);
            db.SaveChanges();
            return Json("Contract deleted successfully!", JsonRequestBehavior.AllowGet);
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
