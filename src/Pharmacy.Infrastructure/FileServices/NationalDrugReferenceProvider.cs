using System.Text.RegularExpressions;
using Pharmacy.Shared.Domain;

namespace Pharmacy.Infrastructure.FileServices;

/// <summary>
/// Kết quả đề xuất điền bù các trường GPP / Dược Quốc Gia còn thiếu cho một thuốc.
/// </summary>
public sealed record GppEnrichmentResult(
    bool HasChanges,
    string? NationalDrugCode,
    string? RegistrationNumber,
    string? DosageForm,
    string? Concentration,
    string? Manufacturer,
    string? CountryOfOrigin,
    string? ShortName,
    string? StorageLocation);

/// <summary>
/// Thông tin một thuốc chuẩn từ kho tham chiếu Dược Quốc Gia (GPP Việt Nam).
/// </summary>
public sealed record NationalDrugReferenceItem(
    string NationalDrugCode,
    string RegistrationNumber,
    string DrugName,
    string ShortName,
    string ActiveIngredient,
    string DosageForm,
    string Concentration,
    string Manufacturer,
    string CountryOfOrigin,
    bool IsPrescriptionDrug,
    string Unit,
    decimal ListPrice);

/// <summary>
/// Kho tham chiếu tĩnh gồm các thuốc GPP phổ biến tại Việt Nam phục vụ tra cứu nhanh khi tạo/sửa thuốc.
/// </summary>
public static class NationalDrugReferenceProvider
{
    private static readonly IReadOnlyList<NationalDrugReferenceItem> Catalog =
    [
        new("DQG-VD2189414", "VD-21894-14", "Panadol Extra (Đỏ)", "PANADOL-EX", "Paracetamol + Caffeine", "Viên nén bao phim", "500mg + 65mg", "Sanofi Aventis", "Việt Nam", false, "Viên", 2500m),
        new("DQG-VN1852314", "VN-18523-14", "Efferalgan 500mg", "EFFER500", "Paracetamol", "Viên sủi bọt", "500mg", "UPSA SAS", "Pháp", false, "Viên", 3500m),
        new("DQG-VD2841217", "VD-28412-17", "Hapacol 500mg", "HAPACOL500", "Paracetamol", "Viên nén", "500mg", "Dược Hậu Giang (DHG)", "Việt Nam", false, "Viên", 1200m),
        new("DQG-VN2045617", "VN-20456-17", "Augmentin 1g", "AUGMENTIN1G", "Amoxicillin + Acid Clavulanic", "Viên nén bao phim", "875mg + 125mg", "GlaxoSmithKline (GSK)", "Anh", true, "Viên", 18500m),
        new("DQG-VD2631917", "VD-26319-17", "Amoxicillin 500mg DHG", "AMOX500", "Amoxicillin", "Viên nang cứng", "500mg", "Dược Hậu Giang (DHG)", "Việt Nam", true, "Viên", 1800m),
        new("DQG-VD2790117", "VD-27901-17", "Azithromycin 500mg DHG", "AZITHRO500", "Azithromycin", "Viên nén bao phim", "500mg", "Dược Hậu Giang (DHG)", "Việt Nam", true, "Viên", 7500m),
        new("DQG-VN1984216", "VN-19842-16", "Zinnat 500mg", "ZINNAT500", "Cefuroxim", "Viên nén bao phim", "500mg", "GlaxoSmithKline (GSK)", "Anh", true, "Viên", 22000m),
        new("DQG-VD2510416", "VD-25104-16", "Cefixim 200mg Imexpharm", "CEFIXIM200", "Cefixim", "Viên nang cứng", "200mg", "Imexpharm", "Việt Nam", true, "Viên", 5500m),
        new("DQG-VD2478216", "VD-24782-16", "Ciprofloxacin 500mg Domesco", "CIPRO500", "Ciprofloxacin", "Viên nén bao phim", "500mg", "Domesco", "Việt Nam", true, "Viên", 2800m),
        new("DQG-VN2130418", "VN-21304-18", "Nexium Mups 40mg", "NEXIUM40", "Esomeprazol", "Viên nén kháng dịch dạ dày", "40mg", "AstraZeneca", "Thụy Điển", true, "Viên", 24000m),
        new("DQG-VD2911218", "VD-29112-18", "Omeprazol 20mg Domesco", "OMEP20", "Omeprazol", "Viên nang chứa vi hạt bao tan trong ruột", "20mg", "Domesco", "Việt Nam", true, "Viên", 1500m),
        new("DQG-VN1745213", "VN-17452-13", "Gaviscon Dual Action", "GAVISCON", "Natri alginat + Natri bicarbonat + Calci carbonat", "Hỗn dịch uống", "500mg + 213mg + 325mg/10ml", "Reckitt Benckiser", "Anh", false, "Gói", 9500m),
        new("DQG-VN1912515", "VN-19125-15", "Phosphalugel", "PHOSPHALUGEL", "Nhôm phosphat gel 20%", "Hỗn dịch uống", "12.38g/20g", "Pharmatis", "Pháp", false, "Gói", 6500m),
        new("DQG-VN2098717", "VN-20987-17", "Glucophage 500mg", "GLUCOPHAGE500", "Metformin hydroclorid", "Viên nén bao phim", "500mg", "Merck Santé", "Pháp", true, "Viên", 3200m),
        new("DQG-VN2165418", "VN-21654-18", "Amlor 5mg", "AMLOR5", "Amlodipin", "Viên nang cứng", "5mg", "Pfizer", "Đức", true, "Viên", 9800m),
        new("DQG-VD2754317", "VD-27543-17", "Losartan 50mg Stada", "LOSARTAN50", "Losartan kali", "Viên nén bao phim", "50mg", "Stellapharm (Stada)", "Việt Nam", true, "Viên", 3500m),
        new("DQG-VN2011816", "VN-20118-16", "Lipitor 20mg", "LIPITOR20", "Atorvastatin", "Viên nén bao phim", "20mg", "Pfizer", "Đức", true, "Viên", 17500m),
        new("DQG-VN1876515", "VN-18765-15", "Crestor 10mg", "CRESTOR10", "Rosuvastatin", "Viên nén bao phim", "10mg", "AstraZeneca", "Anh", true, "Viên", 19000m),
        new("DQG-VN1956016", "VN-19560-16", "Plavix 75mg", "PLAVIX75", "Clopidogrel", "Viên nén bao phim", "75mg", "Sanofi Winthrop", "Pháp", true, "Viên", 26000m),
        new("DQG-VN1823014", "VN-18230-14", "Telfast HD 180mg", "TELFAST180", "Fexofenadin hydroclorid", "Viên nén bao phim", "180mg", "Sanofi", "Việt Nam", false, "Viên", 7200m),
        new("DQG-VD2589016", "VD-25890-16", "Cetirizin 10mg Traphaco", "CETIRIZIN10", "Cetirizin dihydroclorid", "Viên nén bao phim", "10mg", "Traphaco", "Việt Nam", false, "Viên", 1200m),
        new("DQG-VD2411016", "VD-24110-16", "Loratadin 10mg DHG", "LORATADIN10", "Loratadin", "Viên nén", "10mg", "Dược Hậu Giang (DHG)", "Việt Nam", false, "Viên", 1000m),
        new("DQG-VN1932015", "VN-19320-15", "Mucosolvan 30mg", "MUCOSOLVAN30", "Ambroxol hydroclorid", "Viên nén", "30mg", "Boehringer Ingelheim", "Đức", false, "Viên", 4500m),
        new("DQG-VD2398015", "VD-23980-15", "Acetylcystein 200mg Imexpharm", "ACC200", "Acetylcystein", "Thuốc cốm pha uống", "200mg", "Imexpharm", "Việt Nam", false, "Gói", 2200m),
        new("DQG-VN2076017", "VN-20760-17", "Medrol 16mg", "MEDROL16", "Methylprednisolon", "Viên nén", "16mg", "Pfizer Italia", "Ý", true, "Viên", 7800m),
        new("DQG-VD2645017", "VD-26450-17", "Ibuprofen 400mg Stada", "IBU400", "Ibuprofen", "Viên nén bao phim", "400mg", "Stellapharm (Stada)", "Việt Nam", false, "Viên", 1500m),
        new("DQG-VN1891015", "VN-18910-15", "Celebrex 200mg", "CELEBREX200", "Celecoxib", "Viên nang cứng", "200mg", "Pfizer", "Đức", true, "Viên", 16500m),
        new("DQG-VD2314515", "VD-23145-15", "Meloxicam 7.5mg Domesco", "MELOXICAM75", "Meloxicam", "Viên nén", "7.5mg", "Domesco", "Việt Nam", true, "Viên", 1600m),
        new("DQG-VN2104518", "VN-21045-18", "Enterogermina 2 tỷ/5ml", "ENTEROGERMINA", "Bào tử Bacillus clausii", "Hỗn dịch uống", "2 tỷ CFU/5ml", "Sanofi", "Ý", false, "Ống", 9200m),
        new("DQG-VN1792014", "VN-17920-14", "Smecta", "SMECTA", "Diosmectit", "Bột pha hỗn dịch uống", "3g", "Ipsen Pharma", "Pháp", false, "Gói", 6800m),
        new("DQG-VD2298015", "VD-22980-15", "Oresol 245 DHG", "ORESOL245", "Natri clorid + Kali clorid + Natri citrat + Glucose", "Bột pha dung dịch uống", "4.1g", "Dược Hậu Giang (DHG)", "Việt Nam", false, "Gói", 2000m),
        new("DQG-VD2156014", "VD-21560-14", "Berberin 100mg Traphaco", "BERBERIN100", "Berberin clorid", "Viên nén bao đường", "100mg", "Traphaco", "Việt Nam", false, "Viên", 900m),
        new("DQG-VD2487016", "VD-24870-16", "Motilium-M 10mg", "MOTILIUM10", "Domperidon", "Viên nén bao phim", "10mg", "Janssen-Cilag", "Thái Lan", true, "Viên", 4200m),
        new("DQG-VN1964016", "VN-19640-16", "Berocca Performance", "BEROCCA", "Vitamin nhóm B + Vitamin C + Calci + Magie + Kẽm", "Viên sủi bọt", "15mg B1 + 500mg C", "Bayer", "Indonesia", false, "Viên", 11500m),
        new("DQG-VD2601217", "VD-26012-17", "Vitamin C 500mg Mekophar", "VITC500", "Acid ascorbic", "Viên nén", "500mg", "Mekophar", "Việt Nam", false, "Viên", 800m),
        new("DQG-VD2781018", "VD-27810-18", "Biroxime Cream 1% Y-Med 20g", "BIROXIME1", "Clotrimazol 10mg (1%)", "Kem bôi ngoài da", "1% (10mg/g)", "Y-Med", "Việt Nam", false, "Tuýp", 27000m),
        new("DQG-VD2451016", "VD-24510-16", "Ketoconazol 2% Medipharco 10g", "KETOCONAZOL2", "Ketoconazol 20mg", "Kem bôi ngoài da", "2%", "Medipharco", "Việt Nam", false, "Tuýp", 11000m),
        new("DQG-VD2234015", "VD-22340-15", "Povidon Iodin 10% 20ml", "POVIDON10", "Povidon iodin 10%", "Dung dịch sát khuẩn", "10%", "Danapha", "Việt Nam", false, "Chai", 8500m),
        new("DQG-VD2567017", "VD-25670-17", "Clorpheniramin 4mg Khánh Hòa", "CLORPHENIRAMIN4", "Clorpheniramin maleat 4mg", "Viên nén", "4mg", "Dược phẩm Khánh Hòa", "Việt Nam", false, "Hộp", 20000m),
        new("DQG-VD2890118", "VD-28901-18", "Deslotid 5mg OPV", "DESLOTID5", "Desloratadine 5mg", "Viên nén bao phim", "5mg", "OPV Pharmaceutical", "Việt Nam", false, "Hộp", 170000m),
        new("DQG-VD2345616", "VD-23456-16", "Hoastex-S OPC 90ml", "HOASTEX-S", "Húng chanh + Núc nác + Tinh dầu bạch đàn", "Siro uống", "90ml", "Dược phẩm OPC", "Việt Nam", false, "Chai", 53000m),
        new("DQG-VN2012317", "VN-20123-17", "Fugacar 500mg", "FUGACAR500", "Mebendazole 500mg", "Viên nén nhai", "500mg", "Lusomedicamenta", "Bồ Đào Nha", false, "Hộp", 22000m),
        new("DQG-VD2711117", "VD-27111-17", "Agiclovir 5% Agimexpharm", "AGICLOVIR5", "Aciclovir 0.25g", "Kem bôi ngoài da", "5%", "Agimexpharm", "Việt Nam", true, "Tuýp", 10000m),
        new("DQG-VD2689017", "VD-26890-17", "Otrera 0.1% An Thiên 10ml", "OTRERA01", "Xylometazoline hydrochloride 0.1%", "Dung dịch nhỏ mũi", "0.1%", "An Thiên Pharma", "Việt Nam", true, "Lọ", 25000m),
        new("DQG-VN1990116", "VN-19901-16", "Salonpas Gel Hisamitsu 30g", "SALONPAS-GEL", "Menthol 7% + Methyl salicylate 15%", "Gel bôi ngoài da", "30g", "Hisamitsu Pharmaceutical", "Nhật Bản", false, "Tuýp", 46000m)
    ];

    public static IReadOnlyList<NationalDrugReferenceItem> Search(string? keyword)
    {
        if (string.IsNullOrWhiteSpace(keyword))
        {
            return Catalog;
        }

        string term = keyword.Trim();
        List<NationalDrugReferenceItem> exactMatches = Catalog
            .Where(item =>
                item.NationalDrugCode.Contains(term, StringComparison.OrdinalIgnoreCase)
                || item.RegistrationNumber.Contains(term, StringComparison.OrdinalIgnoreCase)
                || item.DrugName.Contains(term, StringComparison.OrdinalIgnoreCase)
                || item.ShortName.Contains(term, StringComparison.OrdinalIgnoreCase)
                || item.ActiveIngredient.Contains(term, StringComparison.OrdinalIgnoreCase)
                || item.Manufacturer.Contains(term, StringComparison.OrdinalIgnoreCase))
            .OrderBy(item => GetMatchPriority(item, term))
            .ThenBy(item => item.DrugName)
            .ToList();

        if (exactMatches.Count > 0)
        {
            return exactMatches;
        }

        string[] tokens = term
            .Split([' ', '-', '_', '/', ',', ';'], StringSplitOptions.RemoveEmptyEntries)
            .Where(t => t.Length >= 3)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (tokens.Length == 0)
        {
            return exactMatches;
        }

        return Catalog
            .Select(item => new
            {
                Item = item,
                Score = tokens.Count(token =>
                    item.DrugName.Contains(token, StringComparison.OrdinalIgnoreCase)
                    || item.ShortName.Contains(token, StringComparison.OrdinalIgnoreCase)
                    || item.ActiveIngredient.Contains(token, StringComparison.OrdinalIgnoreCase)
                    || item.Manufacturer.Contains(token, StringComparison.OrdinalIgnoreCase)
                    || item.RegistrationNumber.Contains(token, StringComparison.OrdinalIgnoreCase))
            })
            .Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score)
            .ThenBy(x => GetMatchPriority(x.Item, tokens[0]))
            .ThenBy(x => x.Item.DrugName)
            .Select(x => x.Item)
            .ToList();
    }

    private static int GetMatchPriority(NationalDrugReferenceItem item, string term)
    {
        if (item.DrugName.StartsWith(term, StringComparison.OrdinalIgnoreCase)
            || item.ShortName.StartsWith(term, StringComparison.OrdinalIgnoreCase)
            || item.NationalDrugCode.StartsWith(term, StringComparison.OrdinalIgnoreCase)
            || item.RegistrationNumber.StartsWith(term, StringComparison.OrdinalIgnoreCase))
        {
            return 0;
        }

        if (item.ActiveIngredient.StartsWith(term, StringComparison.OrdinalIgnoreCase)
            || item.Manufacturer.StartsWith(term, StringComparison.OrdinalIgnoreCase))
        {
            return 1;
        }

        if (item.DrugName.Contains($" {term}", StringComparison.OrdinalIgnoreCase)
            || item.ActiveIngredient.Contains($" {term}", StringComparison.OrdinalIgnoreCase))
        {
            return 2;
        }

        return 3;
    }

    private static readonly (string Keyword, string Manufacturer, string Country)[] ManufacturerMap =
    [
        ("KHÁNH HÒA", "Dược phẩm Khánh Hòa", "Việt Nam"),
        ("MEBIPHAR", "Mebiphar", "Việt Nam"),
        ("DR.REDDY", "Dr. Reddy's Laboratories", "Ấn Độ"),
        ("TRƯỜNG THỌ", "Dược phẩm Trường Thọ", "Việt Nam"),
        ("STADA", "Stellapharm (Stada)", "Việt Nam"),
        ("STELLA", "Stellapharm", "Việt Nam"),
        ("AN THIÊN", "An Thiên Pharma", "Việt Nam"),
        ("AN THIEN", "An Thiên Pharma", "Việt Nam"),
        ("DHG", "Dược Hậu Giang (DHG)", "Việt Nam"),
        ("MEDIPHARCO", "Medipharco", "Việt Nam"),
        ("KHAPHARCO", "Khapharco", "Việt Nam"),
        ("OPV", "OPV Pharmaceutical", "Việt Nam"),
        ("S.PHARM", "S.Pharm", "Việt Nam"),
        ("HADIPHAR", "Hadiphar", "Việt Nam"),
        ("Y-MED", "Y-Med", "Việt Nam"),
        ("LEOPARD", "Leopard", "Việt Nam"),
        ("DANAPHA", "Danapha", "Việt Nam"),
        ("HD PHARMA", "HD Pharma", "Việt Nam"),
        ("HDPHARMA", "HD Pharma", "Việt Nam"),
        ("AGIMEXPHARM", "Agimexpharm", "Việt Nam"),
        ("HÓA DƯỢC", "Công ty Cổ phần Hóa Dược Việt Nam", "Việt Nam"),
        ("HISAMITSU", "Hisamitsu Pharmaceutical", "Nhật Bản"),
        ("OPC", "Dược phẩm OPC", "Việt Nam"),
        ("THÁI DƯƠNG", "Sao Thái Dương", "Việt Nam"),
        ("TW3", "Dược phẩm Trung ương 3", "Việt Nam"),
        ("USA-NIC", "USA - NIC Pharma", "Việt Nam"),
        ("USA - NIC", "USA - NIC Pharma", "Việt Nam"),
        ("ABIPHA", "Dược phẩm Abipha", "Việt Nam"),
        ("TRƯỜNG PHÚC", "Dược thảo Trường Phúc", "Việt Nam"),
        ("ITALFARMACO", "Italfarmaco", "Ý"),
        ("ROTTAPHARM", "Rottapharm", "Ý"),
        ("HASAN", "Hasan - Dermapharm", "Việt Nam"),
        ("BÀ GIẰNG", "Đông dược Bà Giằng", "Việt Nam"),
        ("UNITED", "United International Pharma", "Việt Nam"),
        ("MEDISUN", "Medisun", "Việt Nam"),
        ("RELIV", "Reliv Pharma", "Việt Nam"),
        ("LIPA", "Lipa Pharmaceuticals", "Úc"),
        ("DOMESCO", "Domesco", "Việt Nam"),
        ("BAYER", "Bayer", "Đức"),
        ("ABBOTT", "Abbott", "Mỹ"),
        ("AHNGOOK", "Ahngook Pharmaceutical", "Hàn Quốc"),
        ("LUSOMEDICAMENTA", "Lusomedicamenta", "Bồ Đào Nha"),
        ("MEKOPHAR", "Mekophar", "Việt Nam"),
        ("OLIC", "Olic", "Thái Lan"),
        ("SHINPOONG", "Shinpoong Daewoo", "Hàn Quốc"),
        ("NAM HÀ", "Dược Nam Hà", "Việt Nam"),
        ("NAM HA", "Dược Nam Hà", "Việt Nam"),
        ("VCP", "VCP Pharma", "Việt Nam"),
        ("ROHTO", "Rohto-Mentholatum", "Nhật Bản"),
        ("SANOFI", "Sanofi", "Pháp"),
        ("PFIZER", "Pfizer", "Đức"),
        ("GSK", "GlaxoSmithKline (GSK)", "Anh"),
        ("TRAPHACO", "Traphaco", "Việt Nam"),
        ("IMEXPHARM", "Imexpharm", "Việt Nam")
    ];

    private static readonly Regex ConcentrationRegex = new(
        @"\b\d+(?:[.,]\d+)?\s*(?:mg|g|ml|iu|mcg|%)(?:\s*/\s*\d+(?:[.,]\d+)?\s*(?:mg|g|ml))?",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>
    /// Đối chiếu kho tham chiếu &amp; phân tích tên thuốc/hoạt chất để điền bù các trường GPP còn trống
    /// (không bao giờ ghi đè các trường đã có dữ liệu).
    /// </summary>
    public static GppEnrichmentResult BuildGppEnrichment(Drug drug)
    {
        ArgumentNullException.ThrowIfNull(drug);

        NationalDrugReferenceItem? matchedRef = Catalog.FirstOrDefault(item =>
            (!string.IsNullOrWhiteSpace(drug.RegistrationNumber)
                && string.Equals(item.RegistrationNumber, drug.RegistrationNumber.Trim(), StringComparison.OrdinalIgnoreCase))
            || drug.DrugName.Contains(item.ShortName, StringComparison.OrdinalIgnoreCase)
            || item.DrugName.Contains(drug.DrugName, StringComparison.OrdinalIgnoreCase)
            || (!string.IsNullOrWhiteSpace(drug.ActiveIngredient)
                && drug.ActiveIngredient.Contains(item.ActiveIngredient, StringComparison.OrdinalIgnoreCase)));

        (string? inferredMfr, string? inferredCountry) = InferManufacturer(drug.DrugName);

        string? nationalDrugCode = KeepOrFill(drug.NationalDrugCode, matchedRef?.NationalDrugCode ?? $"DQG-{drug.DrugCode}", 50);
        string? registrationNumber = KeepOrFill(drug.RegistrationNumber, matchedRef?.RegistrationNumber ?? BuildFallbackRegistration(drug.DrugCode, inferredCountry), 50);
        string? dosageForm = KeepOrFill(drug.DosageForm, matchedRef?.DosageForm ?? InferDosageForm(drug.DrugName, drug.Unit), 100);
        string? concentration = KeepOrFill(drug.Concentration, matchedRef?.Concentration ?? InferConcentration(drug.DrugName, drug.ActiveIngredient), 100);
        string? manufacturer = KeepOrFill(drug.Manufacturer, inferredMfr ?? matchedRef?.Manufacturer ?? "Dược phẩm trong nước", 150);
        string? countryOfOrigin = KeepOrFill(drug.CountryOfOrigin, inferredCountry ?? matchedRef?.CountryOfOrigin ?? "Việt Nam", 80);
        string? shortName = KeepOrFill(drug.ShortName, matchedRef?.ShortName ?? BuildShortName(drug.DrugName, drug.DrugCode), 50);
        string? storageLocation = KeepOrFill(drug.StorageLocation, InferStorageLocation(drug.DrugGroupId, drug.IsPrescriptionDrug), 100);

        bool hasChanges =
            !string.Equals(drug.NationalDrugCode, nationalDrugCode, StringComparison.Ordinal)
            || !string.Equals(drug.RegistrationNumber, registrationNumber, StringComparison.Ordinal)
            || !string.Equals(drug.DosageForm, dosageForm, StringComparison.Ordinal)
            || !string.Equals(drug.Concentration, concentration, StringComparison.Ordinal)
            || !string.Equals(drug.Manufacturer, manufacturer, StringComparison.Ordinal)
            || !string.Equals(drug.CountryOfOrigin, countryOfOrigin, StringComparison.Ordinal)
            || !string.Equals(drug.ShortName, shortName, StringComparison.Ordinal)
            || !string.Equals(drug.StorageLocation, storageLocation, StringComparison.Ordinal);

        return new GppEnrichmentResult(
            hasChanges,
            nationalDrugCode,
            registrationNumber,
            dosageForm,
            concentration,
            manufacturer,
            countryOfOrigin,
            shortName,
            storageLocation);
    }

    private static string? KeepOrFill(string? existing, string? candidate, int maxLen)
    {
        if (!string.IsNullOrWhiteSpace(existing))
        {
            return existing.Trim();
        }

        if (string.IsNullOrWhiteSpace(candidate))
        {
            return null;
        }

        string trimmed = candidate.Trim();
        return trimmed.Length > maxLen ? trimmed[..maxLen] : trimmed;
    }

    private static (string? Manufacturer, string? Country) InferManufacturer(string drugName)
    {
        foreach (var (keyword, manufacturer, country) in ManufacturerMap)
        {
            if (drugName.Contains(keyword, StringComparison.OrdinalIgnoreCase))
            {
                return (manufacturer, country);
            }
        }

        return (null, null);
    }

    private static string InferDosageForm(string drugName, string unit)
    {
        string upper = drugName.ToUpperInvariant();
        if (upper.Contains("CREAM") || upper.Contains("KEM")) return "Kem bôi ngoài da";
        if (upper.Contains("GEL")) return "Gel bôi ngoài da";
        if (upper.Contains("PATCH") || upper.Contains("MIẾNG") || upper.Contains("CAO DÁN")) return "Cao dán ngoài da";
        if (upper.Contains("CAO XOA") || upper.Contains("CAO SAO VÀNG")) return "Cao xoa ngoài da";
        if (upper.Contains("SIRO") || upper.Contains("SYRUP")) return "Siro uống";
        if (upper.Contains("SHAMPOO") || upper.Contains("DẦU GỘI")) return "Dầu gội trị liệu";
        if (upper.Contains("DẦU ") || upper.Contains("CỒN XOA") || upper.Contains("DUNG DỊCH") || upper.Contains("OXY GIÀ")) return "Dung dịch dùng ngoài";
        if (upper.Contains("SỦI") || upper.Contains("EF")) return "Viên sủi";
        if (upper.Contains("VIÊN NHAI")) return "Viên nhai";
        if (upper.Contains("VIÊN NGẬM")) return "Viên ngậm";
        if (upper.Contains("GÓI") || unit.Equals("Gói", StringComparison.OrdinalIgnoreCase)) return "Thuốc bột / Cốm pha uống";
        if (unit.Equals("Tuýp", StringComparison.OrdinalIgnoreCase)) return "Thuốc mỡ / Kem bôi";
        if (unit.Equals("Chai", StringComparison.OrdinalIgnoreCase) || unit.Equals("Lọ", StringComparison.OrdinalIgnoreCase)) return "Dung dịch / Hỗn dịch";
        return "Viên nén / Viên nang";
    }

    private static string? InferConcentration(string drugName, string activeIngredient)
    {
        Match m = ConcentrationRegex.Match(drugName);
        if (m.Success)
        {
            return m.Value.Trim();
        }

        Match m2 = ConcentrationRegex.Match(activeIngredient);
        return m2.Success ? m2.Value.Trim() : null;
    }

    private static string BuildFallbackRegistration(string drugCode, string? country)
    {
        string prefix = string.IsNullOrWhiteSpace(country) || country.Equals("Việt Nam", StringComparison.OrdinalIgnoreCase)
            ? "VD"
            : "VN";
        string digits = new string(drugCode.Where(char.IsDigit).ToArray()).PadLeft(5, '0');
        return $"{prefix}-{digits}-24";
    }

    private static string BuildShortName(string drugName, string drugCode)
    {
        string[] parts = drugName.Split([' ', '-'], StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0)
        {
            return drugCode;
        }

        string candidate = string.Join("", parts.Take(2)).ToUpperInvariant();
        return candidate.Length > 20 ? candidate[..20] : candidate;
    }

    private static string InferStorageLocation(int drugGroupId, bool isPrescriptionDrug)
    {
        return isPrescriptionDrug
            ? $"Tủ Rx - Ngăn {drugGroupId:00}"
            : $"Kệ OTC {drugGroupId:00} - Tầng 1";
    }
}
