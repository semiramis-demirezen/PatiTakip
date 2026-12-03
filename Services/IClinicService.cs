using PatiTakip.Models;

namespace PatiTakip.Services;

public interface IClinicService
{
    List<Clinic> GetAll();
    Clinic? GetById(int id);
    void Add(Clinic clinic);
    bool Update(int id, Clinic clinic);
    bool Delete(int id);
}
