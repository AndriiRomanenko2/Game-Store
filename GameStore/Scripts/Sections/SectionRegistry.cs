namespace GameStore.Scripts.Sections;

/// <summary>
/// Перелік усіх розділів зі списками. Назва розділу (Name) має збігатися з написом
/// у меню зліва (MainWindow.xaml). Щоб додати новий розділ, додайте його сюди.
/// </summary>
public static class SectionRegistry
{
    public static List<ListSection> CreateAll() => new()
    {
        new GamesSection(),
        KeysSection.Create(),
        CustomersSection.Create(),
        SalesSection.Create(),
        SuppliesSection.Create(),
        DictionarySections.Suppliers(),
        DictionarySections.Publishers(),
        DictionarySections.Developers(),
        DictionarySections.Genres(),
        DictionarySections.Platforms()
    };
}
