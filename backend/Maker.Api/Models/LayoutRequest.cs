using System.ComponentModel.DataAnnotations;

namespace Vinyl.Maker.Api.Models;

/// <summary>
/// Requête pour générer un layout.
/// </summary>
public class LayoutRequest
{
    /// <summary>
    /// Liste des items à placer sur le layout.
    /// </summary>
    [Required]
    [MinLength(1, ErrorMessage = "Au moins un item est requis")]
    public required List<LayoutItemRequest> Items { get; set; }

    /// <summary>
    /// Largeur de la feuille en mm.
    /// </summary>
    [Required]
    [Range(1, 10000, ErrorMessage = "SheetWidthMm doit être entre 1 et 10000 mm")]
    public float SheetWidthMm { get; set; }

    /// <summary>
    /// Marge autour du contenu en mm.
    /// </summary>
    [Range(0, 1000)]
    public float MarginMm { get; set; } = 0;

    /// <summary>
    /// Espacement entre les items en mm.
    /// </summary>
    [Range(0, 1000)]
    public float SpacingMm { get; set; } = 0;

    /// <summary>
    /// Activer les lignes de coupe.
    /// </summary>
    public bool EnableCutLines { get; set; } = false;

    /// <summary>
    /// Dépassement des lignes de coupe en mm.
    /// </summary>
    [Range(0, 100)]
    public float CutLineOverhangMm { get; set; } = 2;
}

/// <summary>
/// Un item à placer dans le layout.
/// </summary>
public class LayoutItemRequest
{
    /// <summary>
    /// ID du fichier (retourné par l'upload).
    /// </summary>
    [Required]
    public required string FileId { get; set; }

    /// <summary>
    /// Quantité de cet item à placer.
    /// </summary>
    [Range(1, 10000)]
    public int Quantity { get; set; } = 1;
}
