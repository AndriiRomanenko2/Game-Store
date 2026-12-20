using GameStore.Scripts.Data;
using GameStore.Scripts.Models;
using GameStore.Scripts.Sections;
using System.Windows;

namespace GameStore;

/// <summary>Швидке додавання запису в розділ через EditWindow (кнопки «+» у формах).</summary>
public static class QuickAdd
{
    /// <summary>Повертає Id створеного запису або null, якщо форму скасовано.</summary>
    public static async Task<int?> CreateAsync(Window owner, Func<string, ListSection?>? getSection,
        string sectionName, Action<FormData>? prefill = null)
    {
        ListSection? section = getSection?.Invoke(sectionName);
        if (section is null) return null;

        FormData form = section.NewForm();
        prefill?.Invoke(form);

        var options = new Dictionary<string, List<FilterOption>>();
        foreach (FormField field in section.FormFields)
        {
            bool needsOptions = field.Kind == FormKind.Lookup || field.Kind == FormKind.MultiLookup;
            if (needsOptions && field.LoadOptions != null)
            {
                options[field.Key] = await field.LoadOptions();
            }
        }

        int? newId = null;
        var dialog = new EditWindow(section.NewTitle, section.FormFields, form, options,
            async data => { newId = await section.InsertAsync(data); }, getSection)
        { Owner = owner };

        return dialog.ShowDialog() == true ? newId : null;
    }
}