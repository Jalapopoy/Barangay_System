using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Net.Http;
using Barangay_System.Models;

namespace Barangay_System.Controllers
{
    public class UserViewController : Controller
    {
        public ActionResult Index()
        {
            IEnumerable<UserViewModel> user = null;

            using (var client = new HttpClient())
            {
                client.BaseAddress = new Uri(Request.Url.GetLeftPart(UriPartial.Authority) + Url.Content("~/api/"));
                //HTTP GET
                var responseTask = client.GetAsync("user");
                responseTask.Wait();

                var result = responseTask.Result;
                if (result.IsSuccessStatusCode)
                {
                    var readTask = result.Content.ReadAsAsync<IList<UserViewModel>>();
                    readTask.Wait();

                    // Show the newest records first in the list page.
                    user = (readTask.Result ?? new List<UserViewModel>())
                        .OrderByDescending(u => u.created_at).ThenByDescending(u => (u.UserID ?? "").Length).ThenByDescending(u => u.UserID)
                        .ToList();
                }
                else // web api sent error response
                {
                    //log response status here

                    user = Enumerable.Empty<UserViewModel>();

                    ModelState.AddModelError(string.Empty, "Server error. Please contact administrator.");
                }
            }
            return View(user);
        }

        public ActionResult Details(string id)
        {
            UserViewModel user = null;

            using (var client = new HttpClient())
            {
                client.BaseAddress = new Uri(Request.Url.GetLeftPart(UriPartial.Authority) + Url.Content("~/api/"));
                //HTTP GET
                var responseTask = client.GetAsync("user?id=" + id.ToString());
                responseTask.Wait();

                var result = responseTask.Result;
                if (result.IsSuccessStatusCode)
                {
                    var readTask = result.Content.ReadAsAsync<UserViewModel>();
                    readTask.Wait();

                    user = readTask.Result;
                }
            }

            return View(user);
        }

        private void PopulateResidents(string selected)
        {
            IList<ResidentViewModel> residents = new List<ResidentViewModel>();

            using (var client = new HttpClient())
            {
                client.BaseAddress = new Uri(Request.Url.GetLeftPart(UriPartial.Authority) + Url.Content("~/api/"));

                var task = client.GetAsync("resident");
                task.Wait();

                if (task.Result.IsSuccessStatusCode)
                {
                    var read = task.Result.Content.ReadAsAsync<IList<ResidentViewModel>>();
                    read.Wait();
                    residents = read.Result;
                }
            }

            ViewBag.Residents = new SelectList(
                residents.Select(r => new
                {
                    ResidentID = r.ResidentID,
                    FullName = r.FirstName + " " + r.LastName
                }),
                "ResidentID", "FullName", selected);
        }

        public ActionResult Create()
        {
            UserViewModel user = new UserViewModel();

            using (var client = new HttpClient())
            {
                client.BaseAddress = new Uri(Request.Url.GetLeftPart(UriPartial.Authority) + Url.Content("~/api/"));

                var responseTask = client.GetAsync("user");
                responseTask.Wait();

                var result = responseTask.Result;

                if (result.IsSuccessStatusCode)
                {
                    var readTask = result.Content.ReadAsAsync<IList<UserViewModel>>();
                    readTask.Wait();

                    int maxNumber = 0;

                    foreach (var u in readTask.Result)
                    {
                        int number;

                        if (!String.IsNullOrEmpty(u.UserID) &&
                            u.UserID.StartsWith("USR-") &&
                            Int32.TryParse(u.UserID.Substring(4), out number))
                        {
                            if (number > maxNumber)
                                maxNumber = number;
                        }
                    }

                    user.UserID = "USR-" + (maxNumber + 1).ToString("D3");
                }
                else
                {
                    user.UserID = "USR-001";
                }
            }

            PopulateResidents(user.ResidentID);
            return View(user);
        }
        //GET METHOD - CREATE BUTTON ACTION
        [System.Web.Mvc.HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(UserViewModel user)
        {
            using (var client = new HttpClient())
            {
                client.BaseAddress = new Uri(Request.Url.GetLeftPart(UriPartial.Authority) + Url.Content("~/api/"));

                var postTask = client.PostAsJsonAsync<UserViewModel>("user", user);
                postTask.Wait();

                var result = postTask.Result;

                if (result.IsSuccessStatusCode)
                {
                    return RedirectToAction("Index");
                }
            }

            ModelState.AddModelError(
                string.Empty,
                "Server Error. Please contact administrator."
            );

            PopulateResidents(user.ResidentID);

            return View("Create", user);
        }

        public ActionResult Edit(string id)
        {
            UserViewModel user = null;

            using (var client = new HttpClient())
            {
                client.BaseAddress = new Uri(Request.Url.GetLeftPart(UriPartial.Authority) + Url.Content("~/api/"));
                // HTTP GET
                var responseTask = client.GetAsync("user?id=" + Uri.EscapeDataString(id ?? ""));
                responseTask.Wait();

                var result = responseTask.Result;

                if (result.IsSuccessStatusCode)
                {
                    var readTask = result.Content.ReadAsAsync<UserViewModel>();
                    readTask.Wait();

                    user = readTask.Result;
                }
            }

            if (user == null)
            {
                return HttpNotFound();
            }

            // Populate residents dropdown
            PopulateResidents(user.ResidentID);

            return View(user);
        }

        [System.Web.Mvc.HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(UserViewModel user)
        {
            if (ModelState.IsValid)
            {
                using (var client = new HttpClient())
                {
                    client.BaseAddress = new Uri(Request.Url.GetLeftPart(UriPartial.Authority) + Url.Content("~/api/"));
                    // HTTP PUT
                    var putTask = client.PutAsJsonAsync<UserViewModel>("user", user);
                    putTask.Wait();

                    var result = putTask.Result;

                    if (result.IsSuccessStatusCode)
                    {
                        return RedirectToAction("Index");
                    }

                    ModelState.AddModelError(
                        "",
                        "Unable to update user."
                    );
                }
            }

            // Reload dropdown if validation or update fails
            PopulateResidents(user.ResidentID);

            return View(user);
        }

        public ActionResult Delete(string id)
        {
            UserViewModel user = null;

            using (var client = new HttpClient())
            {
                client.BaseAddress = new Uri(Request.Url.GetLeftPart(UriPartial.Authority) + Url.Content("~/api/"));
                //HTTP GET
                var responseTask = client.GetAsync("user?id=" + id.ToString());
                responseTask.Wait();

                var result = responseTask.Result;
                if (result.IsSuccessStatusCode)
                {
                    var readTask = result.Content.ReadAsAsync<UserViewModel>();
                    readTask.Wait();

                    user = readTask.Result;
                }
            }
            return View(user);
        }

        [System.Web.Mvc.HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(string id, FormCollection collection)
        {
            if (id == Convert.ToString(Session["UserID"]))
            {
                TempData["Error"] = "You cannot delete the account you are signed in with.";
                return RedirectToAction("Index");
            }
            using (var client = new HttpClient())
            {
                client.BaseAddress = new Uri(Request.Url.GetLeftPart(UriPartial.Authority) + Url.Content("~/api/"));

                var deleteTask = client.DeleteAsync("user/" + Uri.EscapeDataString(id ?? ""));
                deleteTask.Wait();

                var result = deleteTask.Result;
                if (result.IsSuccessStatusCode)
                {
                    return RedirectToAction("Index");
                }

                TempData["Error"] = "This record cannot be deleted because other records use it.";
                return RedirectToAction("Index");
            }
        }

    }
}
