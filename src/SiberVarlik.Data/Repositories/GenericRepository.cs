using Microsoft.EntityFrameworkCore;
using SiberVarlik.Core.Entities;
using SiberVarlik.Core.Exceptions;
using SiberVarlik.Core.Interfaces;
using SiberVarlik.Data.Context;

namespace SiberVarlik.Data.Repositories;

/// <summary>
/// Generic Repository uygulaması. EF Core üzerinden tip güvenli CRUD işlemleri sunar.
/// </summary>
public class GenericRepository<T> : IRepository<T> where T : BaseEntity
{
    protected readonly AppDbContext _context;
    protected readonly DbSet<T> _dbSet;

    public GenericRepository(AppDbContext context)
    {
        _context = context;
        _dbSet = context.Set<T>();
    }

    public virtual List<T> TumunuGetir()
    {
        return _dbSet.AsNoTracking().ToList();
    }

    public virtual T? IdIleGetir(int id)
    {
        return _dbSet.Find(id);
    }

    public virtual void Ekle(T entity)
    {
        entity.OlusturmaTarihi = DateTime.Now;
        _dbSet.Add(entity);
    }

    public virtual void Guncelle(T entity)
    {
        entity.GuncellemeTarihi = DateTime.Now;
        _dbSet.Update(entity);
    }

    public virtual void Sil(int id)
    {
        var kayit = _dbSet.Find(id) ?? throw new KayitBulunamadiException(typeof(T).Name, id);
        _dbSet.Remove(kayit);
    }

    public void Kaydet()
    {
        _context.SaveChanges();
    }
}
