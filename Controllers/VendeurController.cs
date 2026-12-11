using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using BoutiqueEnLigne.Models;
using BoutiqueEnLigne.Models.User;
using BoutiqueEnLigne.Data;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace BoutiqueEnLigne.Controllers
{
    [Authorize(Roles = "Vendeur")]
    public class VendeurController : Controller
    {
        private readonly BoutiqueEnLigneContext _context;

        public VendeurController(BoutiqueEnLigneContext context)
        {
            _context = context;
        }

        [AllowAnonymous]
        [HttpGet("/vendeur")]
        public IActionResult Connexion()
        {
            if (User.IsInRole(nameof(RoleUtilisateur.Vendeur)))
            {
                return Redirect("/Vendeur/Index");
            }

            return View();
        }

        [AllowAnonymous]
        [HttpPost("/vendeur")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Connexion(string email, string motDePasse)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(motDePasse))
            {
                ViewBag.Error = "Veuillez remplir tous les champs";
                return View();
            }

            var utilisateur = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (utilisateur == null || !MotDePasseValide(utilisateur, motDePasse, out var enClair))
            {
                ViewBag.Error = "Email ou mot de passe incorrect";
                return View();
            }

            if (enClair)
            {
                utilisateur.MotDePasse = BCrypt.Net.BCrypt.HashPassword(motDePasse);
                await _context.SaveChangesAsync();
            }

            if (utilisateur.Role != RoleUtilisateur.Vendeur)
            {
                ViewBag.Error = "Cette entrée est réservée aux vendeurs.";
                return View();
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, utilisateur.Email),
                new Claim(ClaimTypes.Role, utilisateur.Role.ToString()),
                new Claim(ClaimTypes.NameIdentifier, utilisateur.Id.ToString())
            };
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)),
                new AuthenticationProperties
                {
                    IsPersistent = true,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7)
                });

            return Redirect("/Vendeur/Index");
        }

        public async Task<IActionResult> Index()
        {
            var vendeurId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            var produits = await _context.ProduitsVendeurs
                .Where(p => p.VendeurId == vendeurId)
                .ToListAsync();
            return View(produits);
        }

        public IActionResult AjouterProduit()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AjouterProduit(ProduitVendeur produit)
        {
            ModelState.Remove(nameof(ProduitVendeur.Vendeur));
            if (ModelState.IsValid)
            {
                var vendeurId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
                produit.VendeurId = vendeurId;
                produit.Vendeur = null;
                produit.DateAjout = DateTime.Now;
                produit.EstActif = true;

                _context.Add(produit);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(produit);
        }

        public async Task<IActionResult> ModifierProduit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var vendeurId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            var produit = await _context.ProduitsVendeurs
                .FirstOrDefaultAsync(p => p.Id == id && p.VendeurId == vendeurId);

            if (produit == null)
            {
                return NotFound();
            }

            return View(produit);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ModifierProduit(int id, ProduitVendeur produit)
        {
            if (id != produit.Id)
            {
                return NotFound();
            }

            ModelState.Remove(nameof(ProduitVendeur.Vendeur));
            var vendeurId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            var appartientAuVendeur = await _context.ProduitsVendeurs
                .AnyAsync(p => p.Id == id && p.VendeurId == vendeurId);
            if (!appartientAuVendeur)
            {
                return Forbid();
            }

            produit.VendeurId = vendeurId;
            produit.Vendeur = null;

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(produit);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ProduitExists(produit.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            return View(produit);
        }

        public async Task<IActionResult> SupprimerProduit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var vendeurId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            var produit = await _context.ProduitsVendeurs
                .FirstOrDefaultAsync(p => p.Id == id && p.VendeurId == vendeurId);

            if (produit == null)
            {
                return NotFound();
            }

            return View(produit);
        }

        [HttpPost, ActionName("SupprimerProduit")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SupprimerProduitConfirm(int id)
        {
            var vendeurId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            var produit = await _context.ProduitsVendeurs
                .FirstOrDefaultAsync(p => p.Id == id && p.VendeurId == vendeurId);

            if (produit != null)
            {
                _context.ProduitsVendeurs.Remove(produit);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Ventes()
        {
            var vendeurId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            var ventes = await _context.Commandes
                .Include(c => c.Produits)
                .Where(c => c.Produits.Any(p => p.VendeurId == vendeurId))
                .ToListAsync();

            return View(ventes);
        }

        private static bool MotDePasseValide(User compte, string motDePasse, out bool enClair)
        {
            enClair = false;
            try
            {
                return BCrypt.Net.BCrypt.Verify(motDePasse, compte.MotDePasse);
            }
            catch (Exception)
            {
                enClair = compte.MotDePasse == motDePasse;
                return enClair;
            }
        }

        private bool ProduitExists(int id)
        {
            return _context.ProduitsVendeurs.Any(e => e.Id == id);
        }
    }
} 