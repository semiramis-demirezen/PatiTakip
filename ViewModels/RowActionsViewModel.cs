namespace PatiTakip.ViewModels;

public class RowActionsViewModel
{
    public string Controller { get; set; } = string.Empty;
    public int Id { get; set; }
    public bool ShowDetails { get; set; }
    public bool ShowEdit { get; set; } = true;
    public bool ShowDelete { get; set; } = true;
}
