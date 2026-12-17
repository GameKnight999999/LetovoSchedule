using System.ComponentModel.DataAnnotations;

namespace LetovoSchedule.Data;

/// <summary>
/// Запись расписания: мероприятие школы.
/// </summary>
public class ScheduleEvent
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Укажите дату и время мероприятия")]
    [Display(Name = "Дата и время")]
    public DateTime StartsAt { get; set; }

    [Required(ErrorMessage = "Укажите название")]
    [StringLength(200, ErrorMessage = "Название не должно превышать 200 символов")]
    [Display(Name = "Название")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Укажите описание")]
    [Display(Name = "Описание")]
    public string Description { get; set; } = string.Empty;
}
