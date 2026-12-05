using SiberVarlik.Core.Entities;
using SiberVarlik.Core.Interfaces;
using SiberVarlik.Data.Context;
using SiberVarlik.Data.Repositories;

namespace SiberVarlik.Business.Services;

public class SorumluService : ISorumluService
{
    private readonly IRepository<Sorumlu> _repository;

    public SorumluService(AppDbContext context)
    {
        _repository = new GenericRepository<Sorumlu>(context);
    }

    public List<Sorumlu> TumSorumlulariGetir()
    {
        return _repository.TumunuGetir().OrderBy(s => s.AdSoyad).ToList();
    }

    public void SorumluEkle(Sorumlu sorumlu)
    {
        _repository.Ekle(sorumlu);
        _repository.Kaydet();
    }

    public void SorumluSil(int id)
    {
        _repository.Sil(id);
        _repository.Kaydet();
    }
}
