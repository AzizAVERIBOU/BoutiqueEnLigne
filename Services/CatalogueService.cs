using BoutiqueEnLigne.Data;
using BoutiqueEnLigne.Models;
using Microsoft.EntityFrameworkCore;

namespace BoutiqueEnLigne.Services
{
    /// <summary>
    /// Lit le catalogue local. Seuls les articles actifs de ProduitsVendeurs sont exposés.
    /// </summary>
    public class CatalogueService
    {
        private readonly BoutiqueEnLigneContext _context;

        public CatalogueService(BoutiqueEnLigneContext context)
        {
            _context = context;
        }

        public async Task<(List<Product> Produits, int Total)> PageAsync(
            int page,
            int taille,
            string? categorie = null,
            string? recherche = null)
        {
            if (page < 1)
            {
                page = 1;
            }

            var requete = Filtrer(categorie, recherche);
            var total = await requete.CountAsync();
            var articles = await requete
                .OrderByDescending(p => p.DateAjout)
                .Skip((page - 1) * taille)
                .Take(taille)
                .ToListAsync();

            return (articles.Select(VersFiche).ToList(), total);
        }

        public async Task<Product?> FicheAsync(int id)
        {
            var article = await Actifs().FirstOrDefaultAsync(p => p.Id == id);
            return article == null ? null : VersFiche(article);
        }

        public async Task<List<CategoryViewModel>> CategoriesAsync()
        {
            return await Actifs()
                .GroupBy(p => p.Categorie)
                .Select(g => new CategoryViewModel
                {
                    Nom = g.Key,
                    NombreProduits = g.Count()
                })
                .OrderBy(c => c.Nom)
                .ToListAsync();
        }

        private IQueryable<ProduitVendeur> Filtrer(string? categorie, string? recherche)
        {
            var requete = Actifs();

            if (!string.IsNullOrWhiteSpace(categorie))
            {
                requete = requete.Where(p => p.Categorie == categorie);
            }

            if (!string.IsNullOrWhiteSpace(recherche))
            {
                var terme = recherche.Trim();
                requete = requete.Where(p =>
                    p.Nom.Contains(terme) ||
                    p.Description.Contains(terme) ||
                    p.Categorie.Contains(terme));
            }

            return requete;
        }

        private IQueryable<ProduitVendeur> Actifs()
        {
            return _context.ProduitsVendeurs.AsNoTracking().Where(p => p.EstActif);
        }

        private static Product VersFiche(ProduitVendeur article)
        {
            return new Product
            {
                ProduitId = article.Id,
                Nom = article.Nom,
                Description = article.Description,
                Prix = article.Prix,
                Categorie = article.Categorie,
                Image = article.ImageUrl ?? string.Empty,
                Images = new List<string>(),
                Quantite = article.QuantiteEnStock,
                Disponibilite = article.QuantiteEnStock > 0
                    ? DisponibiliteProduit.Stock
                    : DisponibiliteProduit.Rupture,
                VendeurId = article.VendeurId,
                DateAjout = article.DateAjout,
                Marque = string.Empty,
                Note = 0,
                PourcentageReduction = 0
            };
        }
    }
}
