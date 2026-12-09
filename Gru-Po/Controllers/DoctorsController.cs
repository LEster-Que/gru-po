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
    public class DoctorsController : SiteController
    {
        private readonly DoctorService _doctors;
        private readonly AppointmentService _appointments;

        public DoctorsController(DoctorService doctors, AppointmentService appointments)
        {
            _doctors = doctors;
            _appointments = appointments;
        }

        // Anyone logged in can look at doctors (patients need this to request an appointment)
        public IActionResult Index(string? specialization)
        {
            ViewBag.Specialization = specialization;
            return View(_doctors.GetAll(specialization, activeOnly: false));
        }

        // A doctor's profile, weekly schedule, and the free time slots on a chosen day
        public IActionResult Details(int id, DateTime? date)
        {
            var result = _doctors.Get(id);
            if (!result.Succeeded) return ShowFailure(result);

            var day = (date ?? DateTime.Today.AddDays(1)).Date;
            var slots = _appointments.GetOpenSlots(id, day);

            return View(new DoctorDetailsViewModel
            {
                Doctor = result.Value!,
                Date = day,
                OpenSlots = slots.Value?.AvailableSlots ?? new List<DateTime>()
            });
        }

        // ---------- admin: add (also creates the doctor's login) ----------
        [HttpGet]
        [Authorize(Roles = Roles.Admin)]
        public IActionResult Create() => View(new CreateDoctorRequest());

        [HttpPost]
        [Authorize(Roles = Roles.Admin)]
        public IActionResult Create(CreateDoctorRequest request)
        {
            if (!ModelState.IsValid) return View(request);

            var result = _doctors.Create(request);
            if (!result.Succeeded) return FailedForm(result, request);

            Notice($"{result.Value!.FullName} was added and can log in with {result.Value.Email}. Now set their weekly schedule.");
            return RedirectToAction(nameof(Schedule), new { id = result.Value.Id });
        }

        // ---------- admin: edit profile ----------
        [HttpGet]
        [Authorize(Roles = Roles.Admin)]
        public IActionResult Edit(int id)
        {
            var result = _doctors.Get(id);
            if (!result.Succeeded) return ShowFailure(result);

            var d = result.Value!;
            ViewBag.LoginEmail = d.Email;
            return View(new DoctorRequest
            {
                Id = d.Id,
                FullName = d.FullName,
                Specialization = d.Specialization,
                Phone = d.Phone,
                IsActive = d.IsActive
            });
        }

        [HttpPost]
        [Authorize(Roles = Roles.Admin)]
        public IActionResult Edit(int id, DoctorRequest request)
        {
            request.Id = id;
            ViewBag.LoginEmail = _doctors.Get(id).Value?.Email;
            if (!ModelState.IsValid) return View(request);

            var result = _doctors.Update(id, request);
            if (!result.Succeeded) return FailedForm(result, request);

            Notice("Doctor was updated.");
            return RedirectToAction(nameof(Details), new { id });
        }

        // ---------- admin: delete ----------
        [HttpGet]
        [Authorize(Roles = Roles.Admin)]
        public IActionResult Delete(int id)
        {
            var result = _doctors.Get(id);
            return result.Succeeded ? View(result.Value) : ShowFailure(result);
        }

        [HttpPost, ActionName("Delete")]
        [Authorize(Roles = Roles.Admin)]
        public IActionResult DeleteConfirmed(int id)
        {
            var result = _doctors.Delete(id);
            if (result.Succeeded)
            {
                Notice("Doctor was deleted.");
                return RedirectToAction(nameof(Index));
            }

            Warn(result.Error);
            return result.Kind == ErrorKind.NotFound
                ? RedirectToAction(nameof(Index))
                : RedirectToAction(nameof(Details), new { id });
        }

        // ---------- admin: weekly availability schedule ----------
        [HttpGet]
        [Authorize(Roles = Roles.Admin)]
        public IActionResult Schedule(int id)
        {
            var result = _doctors.Get(id);
            return result.Succeeded ? View(result.Value) : ShowFailure(result);
        }

        [HttpPost]
        [Authorize(Roles = Roles.Admin)]
        public IActionResult AddSlot(int id, DayOfWeek? day, TimeOnly? start, TimeOnly? end)
        {
            var doctor = _doctors.Get(id);
            if (!doctor.Succeeded) return ShowFailure(doctor);
            if (day == null || start == null || end == null)
            {
                Warn("Choose a day, a start time and an end time.");
                return RedirectToAction(nameof(Schedule), new { id });
            }

            var slots = ToRequests(doctor.Value!.Availability);
            slots.Add(new AvailabilitySlotRequest { Day = day, StartTime = start, EndTime = end });
            return SaveSchedule(id, slots, "Time added to the schedule.");
        }

        [HttpPost]
        [Authorize(Roles = Roles.Admin)]
        public IActionResult RemoveSlot(int id, int index)
        {
            var doctor = _doctors.Get(id);
            if (!doctor.Succeeded) return ShowFailure(doctor);

            var slots = ToRequests(doctor.Value!.Availability);
            if (index < 0 || index >= slots.Count) return RedirectToAction(nameof(Schedule), new { id });

            slots.RemoveAt(index);
            return SaveSchedule(id, slots, "Time removed from the schedule.");
        }

        private IActionResult SaveSchedule(int id, List<AvailabilitySlotRequest> slots, string successMessage)
        {
            var result = _doctors.SetAvailability(id, slots);
            if (result.Succeeded) Notice(successMessage);
            else Warn(result.Error);
            return RedirectToAction(nameof(Schedule), new { id });
        }

        private static List<AvailabilitySlotRequest> ToRequests(List<AvailabilitySlot> slots) =>
            slots.Select(s => new AvailabilitySlotRequest { Day = s.Day, StartTime = s.StartTime, EndTime = s.EndTime }).ToList();
    }
}
