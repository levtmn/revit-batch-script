namespace RevitBatch.Core;

// Diagnostic evidence only: this does not authorize or perform an open operation.
public static class UiCentralOpenReadiness
{
    public static void Check(UiDefaultSample sample, string expected, int pid)
    {
        var menu = sample.Accessibility?.OpenMenu ?? throw new InvalidDataException("Нет связанного меню рабочих наборов.");
        _ = UiMenuProposal.CheckedAll(menu, sample, expected, pid);
        var controls = sample.Controls ?? throw new InvalidDataException("Нет элементов окна открытия.");
        foreach (var option in new[] { (Id: 3601, Name: "Создать новый локальный"),
                     (Id: 2274, Name: "Отсоединить от файла хранилища"), (Id: 2275, Name: "Проверить") })
        {
            var matches = controls.Where(c => c.ControlId == option.Id).ToArray();
            if (matches.Length != 1) throw new InvalidDataException("Флажок не определён однозначно: " + option.Name);
            var c = matches[0];
            if (c.Handle <= 0 || c.ParentHandle != sample.WindowHandle || c.Pid != pid || c.ClassName != "Button" ||
                !c.Visible || !c.Enabled || c.Text.Replace("&", "", StringComparison.Ordinal) != option.Name ||
                c.Style == null || (c.Style.Value & 0xF) != 3 || c.ButtonState != 0)
                throw new InvalidDataException("Не подтверждён снятый флажок: " + option.Name);
        }
    }
}
