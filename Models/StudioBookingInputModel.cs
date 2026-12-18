using System.ComponentModel.DataAnnotations;

namespace TuneCartASP.Models;

public sealed class StudioBookingInputModel
{
    [Range(1, int.MaxValue)]
    public int StudioRoomId { get; set; }

    [Required]
    [DataType(DataType.Date)]
    public DateTime? BookingDate { get; set; }

    [Required]
    [StringLength(32)]
    public string? TimeSlot { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }
}
