using gru_po.Models;
using gru_po.Models.Requests;
using gru_po.Models.ViewModels;
using gru_po.Security;
using gru_po.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace gru_po.Controllers
{
    [Authorize]
    public class PatientsController : SiteController
    {
        private readonly PatientService _patients;
        private readonly AppointmentService _appointments;
        private readonly ConsultationService _consultations;

        public PatientsController(PatientService patients, AppointmentService appointments, ConsultationService consultations)
        {
            _patients = patients;
            _appointments = appointments;
            _consultations = consultations;
        }

        // Admin: all patients.  Doctor: only their assigned patients.
        [Authorize(Roles = Roles.AdminOrDoctor)]
        public IActionResult Index(string? search)
        {
            ViewBag.Search = search;
            return View(_patients.Search(Me, search));
        }

        // Profile and medical details, with their appointments and consultation records
        [Authorize(Roles = Roles.AdminOrDoctor)]
        public IActionResult Details(int id)
        {
            var result = _patients.Get(Me, id);
            if (!result.Succeeded) return ShowFailure(result);

            return View(new PatientDetailsViewModel
            {
                Patient = result.Value!,
                Appointments = _appointments.List(Me, new AppointmentQuery { PatientId = id }),
                Consultations = _consultations.List(Me, id)
            });
        }

        // ---------- admin: add ----------
        [HttpGet]
        [Authorize(Roles = Roles.Admin)]
        public IActionResult Create() => View(new PatientRequest());

        [HttpPost]
        [Authorize(Roles = Roles.Admin)]
        public IActionResult Create(PatientRequest request)
        {
            if (!ModelState.IsValid) return View(request);

            var result = _patients.Create(request);
            if (!result.Succeeded) return FailedForm(result, request);

            Notice($"Patient {result.Value!.FullName} was added.");
            return RedirectToAction(nameof(Details), new { id = result.Value.Id });
        }

        // ---------- admin: edit ----------
        [HttpGet]
        [Authorize(Roles = Roles.Admin)]
        public IActionResult Edit(int id)
        {
            var result = _patients.Get(Me, id);
            return result.Succeeded ? View(ToRequest(result.Value!)) : ShowFailure(result);
        }

        [HttpPost]
        [Authorize(Roles = Roles.Admin)]
        public IActionResult Edit(int id, PatientRequest request)
        {
            request.Id = id;
            if (!ModelState.IsValid) return View(request);

            var result = _patients.Update(id, request);
            if (!result.Succeeded) return FailedForm(result, request);

            Notice("Patient was updated.");
            return RedirectToAction(nameof(Details), new { id });
        }

        // ---------- admin: delete (confirmation page, then the real delete) ----------
        [HttpGet]
        [Authorize(Roles = Roles.Admin)]
        public IActionResult Delete(int id)
        {
            var result = _patients.Get(Me, id);
            return result.Succeeded ? View(result.Value) : ShowFailure(result);
        }

        [HttpPost, ActionName("Delete")]
        [Authorize(Roles = Roles.Admin)]
        public IActionResult DeleteConfirmed(int id)
        {
            var result = _patients.Delete(id);
            if (result.Succeeded)
            {
                Notice("Patient was deleted.");
                return RedirectToAction(nameof(Index));
            }

            Warn(result.Error);
            return result.Kind == ErrorKind.NotFound
                ? RedirectToAction(nameof(Index))
                : RedirectToAction(nameof(Details), new { id });
        }

        // ---------- a patient viewing / updating their own details ----------
        [HttpGet]
        [Authorize(Roles = Roles.Patient)]
        public IActionResult Mine()
        {
            if (Me.PatientId is not int id) return NotFound();
            var result = _patients.Get(Me, id);
            return result.Succeeded ? View(ToRequest(result.Value!)) : ShowFailure(result);
        }

        [HttpPost]
        [Authorize(Roles = Roles.Patient)]
        public IActionResult Mine(PatientRequest request)
        {
            if (Me.PatientId is not int id) return NotFound();
            request.Id = id;
            if (!ModelState.IsValid) return View(request);

            var result = _patients.Update(id, request);
            if (!result.Succeeded) return FailedForm(result, request);

            Notice("Your details were updated.");
            return RedirectToAction(nameof(Mine));
        }

        private static PatientRequest ToRequest(Patient p) => new()
        {
            Id = p.Id,
            FullName = p.FullName,
            DateOfBirth = p.DateOfBirth,
            Gender = p.Gender,
            Phone = p.Phone,
            Address = p.Address,
            Notes = p.Notes
        };
    }
}
