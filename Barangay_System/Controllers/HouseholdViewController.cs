using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Net.Http;
using Barangay_System.Models;

namespace Barangay_System.Controllers
{
    public class HouseholdViewController : Controller
    {
        // Resolve resident names from the existing API; no new database field is required.
        private IList<ResidentViewModel> LoadResidents()
        {
            using (var client = new HttpClient())
            {
                client.BaseAddress = new Uri(Request.Url.GetLeftPart(UriPartial.Authority) + Url.Content("~/api/"));
                var response = client.GetAsync("resident").Result;
                if (!response.IsSuccessStatusCode)
                    throw new HttpException(503, "Unable to load resident records.");

                return response.Content.ReadAsAsync<IList<ResidentViewModel>>().Result
                    ?? new List<ResidentViewModel>();
            }
        }

        private static string FullName(ResidentViewModel resident)
        {
            return String.Join(" ", new[] {
                resident.FirstName, resident.MiddleName, resident.LastName
            }.Where(part => !String.IsNullOrWhiteSpace(part))).Trim();
        }

        private void SetHeadResidentNames(IEnumerable<HouseholdViewModel> households)
        {
            var residents = LoadResidents().ToDictionary(r => r.ResidentID, StringComparer.OrdinalIgnoreCase);
            foreach (var house in households.Where(h => h != null))
            {
                ResidentViewModel resident;
                house.HeadResidentName = !String.IsNullOrEmpty(house.HeadResidentID)
                    && residents.TryGetValue(house.HeadResidentID, out resident)
                    ? FullName(resident) : null;
            }
        }

        private void PopulateHeadResidents(HouseholdViewModel house)
        {
            var residents = LoadResidents()
                .Where(r => r.HouseholdID == house.HouseholdID)
                .OrderBy(r => r.LastName).ThenBy(r => r.FirstName).ToList();
            ViewBag.HeadResidentOptions = new SelectList(
                residents.Select(r => new SelectListItem {
                    Value = r.ResidentID,
                    Text = FullName(r) + " (" + r.ResidentID + ")"
                }), "Value", "Text", house.HeadResidentID);
        }

        public ActionResult Index()
        {
            IEnumerable<HouseholdViewModel> house = null;

            using (var client = new HttpClient())
            {
                client.BaseAddress = new Uri(Request.Url.GetLeftPart(UriPartial.Authority) + Url.Content("~/api/"));
                //HTTP GET
                var responseTask = client.GetAsync("household");
                responseTask.Wait();

                var result = responseTask.Result;
                if (result.IsSuccessStatusCode)
                {
                    var readTask = result.Content.ReadAsAsync<IList<HouseholdViewModel>>();
                    readTask.Wait();

                    // Show the newest records first in the list page.
                    house = (readTask.Result ?? new List<HouseholdViewModel>())
                        .OrderByDescending(h => (h.HouseholdID ?? "").Length).ThenByDescending(h => h.HouseholdID)
                        .ToList();
                }
                else // web api sent error response
                {
                    //log response status here

                    house = Enumerable.Empty<HouseholdViewModel>();

                    ModelState.AddModelError(string.Empty, "Server error. Please contact administrator.");
                }
            }
            SetHeadResidentNames(house);
            return View(house);
        }

        public ActionResult Details(string id)
        {
            HouseholdViewModel house = null;

            using (var client = new HttpClient())
            {
                client.BaseAddress = new Uri(Request.Url.GetLeftPart(UriPartial.Authority) + Url.Content("~/api/"));
                //HTTP GET
                var responseTask = client.GetAsync("household?id=" + id.ToString());
                responseTask.Wait();

                var result = responseTask.Result;
                if (result.IsSuccessStatusCode)
                {
                    var readTask = result.Content.ReadAsAsync<HouseholdViewModel>();
                    readTask.Wait();

                    house = readTask.Result;
                }
            }

            if (house != null) SetHeadResidentNames(new[] { house });
            return View(house);
        }


        public ActionResult Create()
        {
            HouseholdViewModel house = new HouseholdViewModel();

            using (var client = new HttpClient())
            {
                client.BaseAddress = new Uri(Request.Url.GetLeftPart(UriPartial.Authority) + Url.Content("~/api/"));

                var responseTask = client.GetAsync("household");
                responseTask.Wait();

                var result = responseTask.Result;

                if (result.IsSuccessStatusCode)
                {
                    var readTask = result.Content.ReadAsAsync<IList<HouseholdViewModel>>();
                    readTask.Wait();

                    var households = readTask.Result;

                    int maxNumber = 0;

                    foreach (var h in households)
                    {
                        int number;

                        if (!String.IsNullOrEmpty(h.HouseholdID) &&
                            h.HouseholdID.StartsWith("HH-") &&
                            Int32.TryParse(h.HouseholdID.Substring(3), out number))
                        {
                            if (number > maxNumber)
                                maxNumber = number;
                        }
                    }

                    house.HouseholdID = "HH-" + (maxNumber + 1).ToString("D3");
                    house.HouseholdNo = (maxNumber + 1).ToString("D4");
                }
            }

            // Newly created households have no members yet. Assign a head after adding residents.
            house.HeadResidentID = null;
            return View(house);
        }


        //GET METHOD - CREATE BUTTON ACTION
        [System.Web.Mvc.HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(HouseholdViewModel house)
        {
            // The head must be assigned only after the resident is registered in this household.
            house.HeadResidentID = null;
            using (var client = new HttpClient())
            {
                client.BaseAddress = new Uri(Request.Url.GetLeftPart(UriPartial.Authority) + Url.Content("~/api/"));

                var postTask = client.PostAsJsonAsync<HouseholdViewModel>("household", house);
                postTask.Wait();

                var result = postTask.Result;

                if (result.IsSuccessStatusCode)
                {
                    return RedirectToAction("Index");
                }
            }

            ModelState.AddModelError(string.Empty, "Server Error. Please contact administrator.");

            return View("Create", house);
        }

        public ActionResult Edit(string id)
        {
            HouseholdViewModel house = null;

            using (var client = new HttpClient())
            {
                client.BaseAddress = new Uri(Request.Url.GetLeftPart(UriPartial.Authority) + Url.Content("~/api/"));

                var responseTask = client.GetAsync("household?id=" + id);
                responseTask.Wait();

                var result = responseTask.Result;

                if (result.IsSuccessStatusCode)
                {
                    var readTask = result.Content.ReadAsAsync<HouseholdViewModel>();
                    readTask.Wait();

                    house = readTask.Result;
                }
            }

            if (house != null) PopulateHeadResidents(house);
            return View(house);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(HouseholdViewModel house)
        {
            // Server-side validation is repeated in the API to prevent bypass.
            var validResidents = LoadResidents();
            if (!String.IsNullOrWhiteSpace(house.HeadResidentID) &&
                !validResidents.Any(r => r.ResidentID == house.HeadResidentID &&
                                         r.HouseholdID == house.HouseholdID))
            {
                ModelState.AddModelError("HeadResidentID", "Select a resident from this household.");
            }
            if (!ModelState.IsValid)
            {
                PopulateHeadResidents(house);
                return View(house);
            }
            using (var client = new HttpClient())
            {
                client.BaseAddress = new Uri(Request.Url.GetLeftPart(UriPartial.Authority) + Url.Content("~/api/"));

                var putTask = client.PutAsJsonAsync("household", house);
                putTask.Wait();

                var result = putTask.Result;

                if (result.IsSuccessStatusCode)
                {
                    return RedirectToAction("Index");
                }
            }

            ModelState.AddModelError("", "Could not save the household. Please check the selected resident.");
            PopulateHeadResidents(house);
            return View(house);
        }

        public ActionResult Delete(string id)
        {
            HouseholdViewModel house = null;

            using (var client = new HttpClient())
            {
                client.BaseAddress = new Uri(Request.Url.GetLeftPart(UriPartial.Authority) + Url.Content("~/api/"));
                //HTTP GET
                var responseTask = client.GetAsync("household?id=" + id.ToString());
                responseTask.Wait();

                var result = responseTask.Result;
                if (result.IsSuccessStatusCode)
                {
                    var readTask = result.Content.ReadAsAsync<HouseholdViewModel>();
                    readTask.Wait();

                    house = readTask.Result;
                }
            }
            return View(house);
        }

        [System.Web.Mvc.HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(string id, FormCollection collection)
        {
            using (var client = new HttpClient())
            {
                client.BaseAddress = new Uri(Request.Url.GetLeftPart(UriPartial.Authority) + Url.Content("~/api/"));

                var deleteTask = client.DeleteAsync("household/" + id);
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
