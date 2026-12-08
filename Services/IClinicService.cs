using PatiTakip.Models;

namespace PatiTakip.Services;

public interface IClinicService
{
    List<Clinic> GetAll();
    Clinic? GetById(int id);
}
