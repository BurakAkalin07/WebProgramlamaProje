using WebProgramlamaProje.Models;

namespace WebProgramlamaProje.ViewModels;

public class AnaSayfaViewModel
{
    public Klinik? Klinik { get; set; }
    public List<Hizmet> Hizmetler { get; set; } = new();
}