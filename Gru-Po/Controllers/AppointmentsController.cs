using gru_po.Models;
using gru_po.Models.Requests;
using gru_po.Models.ViewModels;
using gru_po.Security;
using gru_po.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace gru_po.Controllers
{
    // Everyone logged in can see appointments, but only the ones that concern them:
    // an admin sees all, a doctor sees their own schedule, a patient sees their own.
    [Authorize]
    public class AppointmentsController : SiteController
    {
        private readonly AppointmentService _appointments;
        private readonly DoctorService _doctors;

        public AppointmentsController(AppointmentService appointments, DoctorService doctors)
        {
            _appointments = appointments;
            _doctors = doctors;
        }

        // The list, with a count per status and an optional status filter
        public IActionResult Index(AppointmentStatus? status)
        {
            return View(new AppointmentIndexViewModel
            {
                Appointments = _appointments.List(Me, new AppointmentQuery { Status = status }),
                Summary = _appointments.Summary(Me),
                Status = status
            });
        }

        public IActionResult Details(int id)
        {
            var result = _appointments.Get(Me, id);
            return result.Succeeded ? View(result.Value) : ShowFailure(result);
        }

        // ---------- patient: request a new appointment ----------
        [HttpGet]
        [Authorize(Roles = Roles.Patient)]
        public IActionResult Create(int? doctorId, DateTime? date)
        {
            LoadDoctors();
            return View(new AppointmentRequest { DoctorId = doctorId, AppointmentDate = date });
        }

        [HttpPost]
        [Authorize(Roles = Roles.Patient)]
        public IActionResult Create(AppointmentRequest request)
        {
            LoadDoctors();
            if (!ModelState.IsValid) return View(request);

            var result = _appointments.Request(Me, request);
            if (!result.Succeeded) return FailedForm(result, request);

            Notice("Appointment requested. It is Pending until the doctor or an admin responds.");
            return RedirectToAction(nameof(Details), new { id = result.Value!.Id });
        }

        // ---------- patient: edit their own Pending request ----------
        [HttpGet]
        [Authorize(Roles = Roles.Patient)]
        public IActionResult Edit(int id)
        {
            var result = _appointments.Get(Me, id);
            if (!result.Succeeded) return ShowFailure(result);
            if (result.Value!.Status != AppointmentStatus.Pending)
            {
                Warn("Only Pending requests can be edited.");
                return RedirectToAction(nameof(Details), new { id });
            }

            LoadDoctors(result.Value.DoctorId);
            return View(new AppointmentRequest
            {
                Id = id,
                DoctorId = result.Value.DoctorId,
                AppointmentDate = result.Value.AppointmentDate,
                Reason = result.Value.Reason
            });
        }

        [HttpPost]
        [Authorize(Roles = Roles.Patient)]
        public IActionResult Edit(int id, AppointmentRequest request)
        {
            request.Id = id;
            LoadDoctors(request.DoctorId);
            if (!ModelState.IsValid) return View(request);

            var result = _appointments.Edit(Me, id, request);
            if (!result.Succeeded) return FailedForm(result, request);

            Notice("Your request was updated.");
            return RedirectToAction(nameof(Details), new { id });
        }

        // ---------- admin: reschedule ----------
        [HttpGet]
        [Authorize(Roles = Roles.Admin)]
        public IActionResult Reschedule(int id)
        {
            var result = _appointments.Get(Me, id);
            if (!result.Succeeded) return ShowFailure(result);

            LoadDoctors(result.Value!.DoctorId);
            ViewBag.Appointment = result.Value;
            return View(new RescheduleRequest
            {
                Id = id,
                AppointmentDate = result.Value.AppointmentDate,
                DoctorId = result.Value.DoctorId
            });
        }

        [HttpPost]
        [Authorize(Roles = Roles.Admin)]
        public IActionResult Reschedule(int id, RescheduleRequest request)
        {
            request.Id = id;
            LoadDoctors(request.DoctorId);
            ViewBag.Appointment = _appointments.Get(Me, id).Value;
            if (!ModelState.IsValid) return View(request);

            var result = _appointments.Reschedule(id, request);
            if (!result.Succeeded) return FailedForm(result, request);

            Notice("Appointment was rescheduled.");
            return RedirectToAction(nameof(Details), new { id });
        }

        // ---------- status changes ----------
        // Admin approves any Pending request; the doctor accepts their own
        [HttpPost]
        [Authorize(Roles = Roles.AdminOrDoctor)]
        public IActionResult Approve(int id) =>
            Change(id, _appointments.Approve(Me, id), Me.IsDoctor ? "Appointment accepted." : "Appointment approved.");

        // Patient cancels their own Pending request, the doctor declines theirs, an admin cancels any open one
        [HttpPost]
        public IActionResult Cancel(int id) =>
            Change(id, _appointments.Cancel(Me, id), Me.IsDoctor ? "Appointment declined." : "Appointment cancelled.");

        [HttpPost]
        [Authorize(Roles = Roles.AdminOrDoctor)]
        public IActionResult Complete(int id) =>
            Change(id, _appointments.Complete(Me, id), "Appointment marked as completed.");

        // After a status button: show the message and go back to the appointment
        private IActionResult Change(int id, Result result, string successMessage)
        {
            if (result.Succeeded) Notice(successMessage);
            else if (result.Kind == ErrorKind.Forbidden) return Forbid();
            else Warn(result.Error);

            return result.Kind == ErrorKind.NotFound
                ? RedirectToAction(nameof(Index))
                : RedirectToAction(nameof(Details), new { id });
        }

        // The doctor drop-down: doctors accepting appointments (plus the current one when editing)
        private void LoadDoctors(int? alsoInclude = null)
        {
            var doctors = _doctors.GetAll(null, activeOnly: false)
                .Where(d => d.IsActive || d.Id == alsoInclude)
                .ToList();
            ViewBag.Doctors = doctors;
        }
    }
}
