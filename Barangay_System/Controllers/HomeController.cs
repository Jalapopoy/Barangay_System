using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Web.Mvc;
using Barangay_System.Models;

namespace Barangay_System.Controllers
{
    public class HomeController : Controller
    {
        public ActionResult Homepage()
        {
            if (Session["UserID"] == null)
                return RedirectToAction("Index");

            // Get the number of records from the existing Web API endpoints.
            // The API returns lists, just like the classroom CRUD controllers.
            bool hasError = false;

            try
            {
                using (var client = new HttpClient())
                {
                    client.BaseAddress = new Uri(Request.Url.GetLeftPart(UriPartial.Authority) + Url.Content("~/api/"));

                    var residentResponse = client.GetAsync("resident").Result;
                    if (residentResponse.IsSuccessStatusCode)
                    {
                        var residents = residentResponse.Content.ReadAsAsync<IList<ResidentViewModel>>().Result;
                        ViewBag.TotalResidents = residents == null ? 0 : residents.Count;
                    }
                    else
                    {
                        hasError = true;
                    }

                    var householdResponse = client.GetAsync("household").Result;
                    if (householdResponse.IsSuccessStatusCode)
                    {
                        var households = householdResponse.Content.ReadAsAsync<IList<HouseholdViewModel>>().Result;
                        ViewBag.TotalHouseholds = households == null ? 0 : households.Count;
                    }
                    else
                    {
                        hasError = true;
                    }

                    var requestResponse = client.GetAsync("request").Result;
                    if (requestResponse.IsSuccessStatusCode)
                    {
                        var requests = requestResponse.Content.ReadAsAsync<IList<RequestViewModel>>().Result;
                        ViewBag.TotalRequests = requests == null ? 0 : requests.Count;
                    }
                    else
                    {
                        hasError = true;
                    }

                    var paymentResponse = client.GetAsync("payment").Result;
                    if (paymentResponse.IsSuccessStatusCode)
                    {
                        var payments = paymentResponse.Content.ReadAsAsync<IList<PaymentViewModel>>().Result;
                        ViewBag.TotalPayments = payments == null ? 0 : payments.Count;
                    }
                    else
                    {
                        hasError = true;
                    }
                }
            }
            catch (Exception)
            {
                // Keep the homepage usable if an API request fails.
                hasError = true;
            }

            if (hasError)
                ViewBag.DashboardError = "Some totals could not be loaded. Check that the Web API and database are running.";

            return View();
        }

        public ActionResult Index()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Index(tbluser u)
        {
            using (var db = new db_barangay_systemEntities())
            {
                var user = db.tblusers.FirstOrDefault(x => x.Username == u.Username && x.Password == u.Password);

                if (user == null)
                {
                    ViewBag.Message = "Invalid username or password";
                    return View();
                }
                if (!string.Equals(user.Status, "Active", StringComparison.OrdinalIgnoreCase))
                {
                    ViewBag.Message = "This account is not active.";
                    return View();
                }
                if (string.Equals(user.Role, "Resident", StringComparison.OrdinalIgnoreCase))
                {
                    ViewBag.Message = "Resident accounts use the resident client application.";
                    return View();
                }
                Session["UserID"] = user.UserID;
                Session["Username"] = user.Username;
                Session["Role"] = user.Role;
                return RedirectToAction("Homepage");
            }
        }

        public ActionResult AccessDenied()
        {
            return View();
        }

        public ActionResult Logout()
        {
            Session.Clear();
            Session.Abandon();
            return RedirectToAction("Index");
        }
    }
}
