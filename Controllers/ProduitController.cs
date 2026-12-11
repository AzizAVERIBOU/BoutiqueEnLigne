using Microsoft.AspNetCore.Mvc;
using BoutiqueEnLigne.Services;
using BoutiqueEnLigne.Models;
using Microsoft.Extensions.Logging;

namespace BoutiqueEnLigne.Controllers
{
    public class ProduitController : Controller
    {
        private readonly CatalogueService _catalogue;
        private readonly ILogger<ProduitController> _logger;

        public ProduitController(CatalogueService catalogue, ILogger<ProduitController> logger)
        {
            _catalogue = catalogue;
            _logger = logger;
        }

        public async Task<IActionResult> Recherche(string recherche, int page = 1)
        {
            try
            {
                _logger.LogInformation("=== Début de la recherche ===");
                _logger.LogInformation("Terme de recherche: {Recherche}, Page: {Page}", recherche, page);

                if (string.IsNullOrWhiteSpace(recherche))
                {
                    _logger.LogInformation("Aucun terme de recherche fourni, redirection vers l'accueil");
                    return RedirectToAction("Index", "Accueil");
                }

                const int productsPerPage = 24;
                var (products, total) = await _catalogue.PageAsync(page, productsPerPage, recherche: recherche);
                var totalPages = (int)Math.Ceiling(total / (double)productsPerPage);

                _logger.LogInformation("Nombre total de résultats trouvés: {Count}", total);

                var viewModel = new AccueilViewModel
                {
                    Products = products,
                    CurrentPage = page,
                    TotalPages = totalPages,
                    ProductsPerPage = productsPerPage,
                    TotalProducts = total,
                    TermeRecherche = recherche
                };

                _logger.LogInformation("=== Fin de la recherche ===");
                return View("~/Views/Accueil/Index.cshtml", viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la recherche");
                return View("~/Views/Accueil/Index.cshtml", new AccueilViewModel { Products = new List<Product>() });
            }
        }
    }
} 