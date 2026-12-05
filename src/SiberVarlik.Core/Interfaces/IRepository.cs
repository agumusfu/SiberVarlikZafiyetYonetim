using SiberVarlik.Core.Entities;

namespace SiberVarlik.Core.Interfaces;

/// <summary>
/// Generic Repository arayüzü. Tüm veritabanı tabloları için ortak CRUD sözleşmesini tanımlar.
/// </summary>
public interface IRepository<T> where T : BaseEntity
{
    List<T> TumunuGetir();
    T? IdIleGetir(int id);
    void Ekle(T entity);
    void Guncelle(T entity);
    void Sil(int id);
    void Kaydet();
}
