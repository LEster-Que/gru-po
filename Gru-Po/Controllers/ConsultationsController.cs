using gru_po.Models;
using gru_po.Models.Requests;
using gru_po.Security;
using gru_po.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace gru_po.Controllers
{
    // Admin: views the consultation log.  Doctor: records and edits their own.  Patient: views their own.
    [Authorize]
    public class ConsultationsController : SiteController
    {
        private readonly ConsultationService _consultations;
        private readonly AppointmentService _appointments;

        public ConsultationsController(ConsultationService consultations, AppointmentService appointments)
        {
            _consultations = consultations;
            _appointments = appointments;
        }

        // Only the records this person may see
        public IActionResult Index() => View(_consultations.List(Me, null));

        public IActionResult Details(int id)
        {
            var result = _consultations.Get(Me, id);
            return result.Succeeded ? View(result.Value) : ShowFailure(result);
        }

        // ---------- doctor: record a consultation ----------
        [HttpGet]
        [Authorize(Roles = Roles.Doctor)]
        public IActionResult Create(int? appointmentId)
        {
            LoadAppointments();
            return View(new ConsultationRequest { AppointmentId = appointmentId });
        }

        [HttpPost]
        [Authorize(Roles = Roles.Doctor)]
        public IActionResult Create(ConsultationRequest request)
        {
            LoadAppointments();
            if (!ModelState.IsValid) return View(request);

            var result = _consultations.Create(Me, request);
            if (!result.Succeeded) return FailedForm(result, request);

            Notice("Consultation record saved.");
            return RedirectToAction(nameof(Details), new { id = result.Value!.Id });
        }

        // ---------- doctor: edit their own record ----------
        [HttpGet]
        [Authorize(Roles = Roles.Doctor)]
        public IActionResult Edit(int id)
        {
            var result = _consultations.Get(Me, id);
            if (!result.Succeeded) return ShowFailure(result);

            ViewBag.Consultation = result.Value;
            return View(new ConsultationUpdateRequest
            {
                Id = id,
                ConsultationDate = result.Value!.ConsultationDate,
                Diagnosis = result.Value.Diagnosis,
                TreatmentNotes = result.Value.TreatmentNotes
            });
        }

        [HttpPost]
        [Authorize(Roles = Roles.Doctor)]
        public IActionResult Edit(int id, ConsultationUpdateRequest request)
        {
            request.Id = id;
            ViewBag.Consultation = _consultations.Get(Me, id).Value;
            if (!ModelState.IsValid) return View(request);

            var result = _consultations.Update(Me, id, request);
            if (!result.Succeeded) return FailedForm(result, request);

            Notice("Consultation record updated.");
            return RedirectToAction(nameof(Details), new { id });
        }

        // The doctor's Approved or Completed appointments that do not have a record yet
        private void LoadAppointments()
        {
            var alreadyRecorded = _consultations.List(Me, null)
                .Where(c => c.AppointmentId != null)
                .Select(c => c.AppointmentId!.Value)
                .ToHashSet();

            ViewBag.Appointments = _appointments.List(Me, new AppointmentQuery())
                .Where(a => a.Status == AppointmentStatus.Approved || a.Status == AppointmentStatus.Completed)
                .Where(a => !alreadyRecorded.Contains(a.Id))
                .ToList();
        }
    }
}
