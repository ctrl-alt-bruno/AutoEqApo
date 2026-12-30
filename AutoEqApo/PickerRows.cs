namespace AutoEqApo;

/// <summary>Linha das listas. São records: linhas iguais não são redesenhadas quando a lista muda.</summary>
public abstract record PickerRow
{
    public virtual bool CanActivate => true;
    public abstract string Label { get; } // para leitores de tela
}

public record SectionRow(string Title) : PickerRow
{
    public override bool CanActivate => false;
    public override string Label => Title;
}

public record MyHeadphoneRow(SavedProfile Profile, bool Active) : PickerRow
{
    public string Name => IndexEntry.SplitVariant(Profile.Name).Base;
    public override string Label => Name + (Active ? T(", em uso") : "");
}

public record BrandRow(Brand Brand) : PickerRow
{
    public string Name => Brand.Name;
    public string Count => $"{Brand.Models.Count:N0}";
    public override string Label => T("{0}, {1} fones", Name, Count);
}

public record ModelRow(HeadphoneModel Model, bool Expanded) : PickerRow
{
    public string Name => Model.Name;
    /// <summary>Só há o que dizer quando a pessoa precisa escolher a versão do fone.</summary>
    public string Detail => Model.Default == null ? T("{0} versões", Model.Measurements.Count) : "";
    public override string Label => $"{Name} {Detail}";
}

public record MeasurementRow(IndexEntry Entry, bool Active, bool Best) : PickerRow
{
    public string Name => Entry.Variant ?? Text.Source(Entry.Source);
    public string? Detail => Entry.Variant != null ? Text.Source(Entry.Source) : null;
    public override string Label => $"{Name} {Detail}" + (Best ? T(", recomendada") : "") + (Active ? T(", em uso") : "");
}

/// <summary>Um aparelho medido.</summary>
public record DeviceRow(MeasuredDevice Device, bool Active) : PickerRow
{
    public string Name => Device.Name;
    public string Detail => $"{Device.When:d}";
    public override string Label => T("{0}, medido em {1}", Name, Detail) + (Active ? T(", em uso") : "");
}

/// <summary>Uma opção de uma lista em que só uma vale: a comparação, a saída ou a entrada.</summary>
public record ChoiceRow(string Name, string? Detail, bool Active, object Value) : PickerRow
{
    public override string Label => $"{Name} {Detail}" + (Active ? T(", em uso") : "");
}

/// <summary>A equalização calculada pelo app, na lista de equalizações do fone.</summary>
public record AutoChoice;

/// <summary>Uma curva alvo na lista.</summary>
public record TargetChoice(string Name);

/// <summary>Abre a lista completa de alvos.</summary>
public record MoreTargets;

/// <summary>Tema e idioma, no menu do app. Nulo segue o Windows.</summary>
public record ThemeChoice(string? Name);
public record LanguageChoice(string? Code);

/// <summary>Uma ação do menu do aparelho.</summary>
public record MenuChoice(Action Run);

static class Text
{
    public static string Source(string? s) => (s ?? "").Replace(" on ", " · ");
}
