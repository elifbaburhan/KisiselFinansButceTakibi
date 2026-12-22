using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using KisiselFinansApp.Models;
using Microsoft.EntityFrameworkCore;

namespace KisiselFinansApp.Data.Depolar
{
    /// <summary>Her varlık türü için ortak veri erişim işlemleri.</summary>
    public interface IDepo<T> where T : TemelVarlik
    {
        T? Bul(int id);
        T Getir(int id);
        List<T> Listele(Expression<Func<T, bool>>? filtre = null);
        bool VarMi(Expression<Func<T, bool>> filtre);
        void Ekle(T varlik);
        void Sil(T varlik);
        IQueryable<T> Sorgu { get; }
    }

    /// <summary>
    /// <see cref="IDepo{T}"/>'nun Entity Framework Core ile genel (generic) uygulaması.
    /// Kaydetme işlemi çağıran servisin <see cref="FinansDbContext.SaveChanges()"/> çağrısıyla yapılır.
    /// </summary>
    public class Depo<T> : IDepo<T> where T : TemelVarlik
    {
        private readonly DbSet<T> _set;

        public Depo(FinansDbContext db)
        {
            ArgumentNullException.ThrowIfNull(db);
            _set = db.Set<T>();
        }

        public IQueryable<T> Sorgu => _set;

        public T? Bul(int id) => _set.Find(id);

        public T Getir(int id) =>
            Bul(id) ?? throw new KeyNotFoundException($"#{id} numaralı {typeof(T).Name} kaydı bulunamadı.");

        public List<T> Listele(Expression<Func<T, bool>>? filtre = null) =>
            (filtre == null ? _set : _set.Where(filtre)).ToList();

        public bool VarMi(Expression<Func<T, bool>> filtre) => _set.Any(filtre);

        public void Ekle(T varlik) => _set.Add(varlik);

        public void Sil(T varlik) => _set.Remove(varlik);
    }
}
