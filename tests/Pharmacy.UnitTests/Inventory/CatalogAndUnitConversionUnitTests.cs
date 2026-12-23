using Moq;
using Pharmacy.Inventory.Domain;
using Pharmacy.Inventory.Repositories;
using Pharmacy.Inventory.Services;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;
using Xunit;

namespace Pharmacy.UnitTests.Inventory;

/// <summary>
/// Unit tests covering Drug and DrugUnitConversion domain invariants and CatalogService workflows.
/// </summary>
public sealed class CatalogAndUnitConversionUnitTests
{
    private static readonly DateTime FixedNow = new(2026, 6, 15, 9, 0, 0);

    private static Drug CreateValidDrug(
        int id = 1,
        string code = "TH-001",
        string name = "Paracetamol 500mg",
        string ingredient = "Paracetamol",
        string unit = "Viên",
        decimal price = 1500m,
        int minStock = 50,
        int? maxStock = 500,
        string? barcode = "8931234567890",
        bool isActive = true) =>
        new(
            drugCode: code,
            drugName: name,
            activeIngredient: ingredient,
            unit: unit,
            listPrice: price,
            minimumStockLevel: minStock,
            isActive: isActive,
            id: id,
            createdAt: FixedNow,
            storageCondition: "Khô ráo < 30°C",
            isReturnable: true,
            barcode: barcode,
            maximumStockLevel: maxStock,
            registrationNumber: "VD-12345-24",
            dosageForm: "Viên nén",
            concentration: "500mg",
            manufacturer: "DHG Pharma",
            isPrescriptionDrug: false,
            storageLocation: "Kệ A1");

    private static Supplier CreateValidSupplier(
        int id = 1,
        string code = "NCC-001",
        string name = "Công ty Dược Hậu Giang",
        bool isActive = true) =>
        new(
            supplierCode: code,
            supplierName: name,
            taxCode: "1800156801",
            phoneNumber: "02923891433",
            email: "sales@dhgpharma.vn",
            address: "Cần Thơ",
            currentDebt: 0m,
            isActive: isActive,
            id: id,
            createdAt: FixedNow,
            contactPerson: "Nguyễn Văn A",
            paymentTermDays: 30);

    private static Mock<ICurrentUserContext> CreateUserMock(UserRole role = UserRole.WarehouseManager)
    {
        var mock = new Mock<ICurrentUserContext>();
        mock.SetupGet(c => c.IsAuthenticated).Returns(true);
        mock.SetupGet(c => c.UserId).Returns(10);
        mock.SetupGet(c => c.Role).Returns(role);
        mock.SetupGet(c => c.Username).Returns(role.ToString().ToLowerInvariant());
        return mock;
    }

    private static CatalogService CreateService(
        Mock<IDrugRepository>? drugRepo = null,
        Mock<ISupplierRepository>? supplierRepo = null,
        Mock<ICurrentUserContext>? userContext = null,
        Mock<IDrugUnitConversionRepository>? conversionRepo = null,
        Mock<IUnitOfWork>? uow = null) =>
        new(
            (drugRepo ?? new Mock<IDrugRepository>()).Object,
            (supplierRepo ?? new Mock<ISupplierRepository>()).Object,
            (userContext ?? CreateUserMock()).Object,
            conversionRepo?.Object,
            uow?.Object);

    [Theory]
    [InlineData("", "Paracetamol", "Paracetamol", "Viên")]
    [InlineData("TH-001", "   ", "Paracetamol", "Viên")]
    [InlineData("TH-001", "Paracetamol", "", "Viên")]
    [InlineData("TH-001", "Paracetamol", "Paracetamol", "")]
    public void Drug_Constructor_WithBlankRequiredFields_ThrowsValidationDomainException(
        string code,
        string name,
        string ingredient,
        string unit)
    {
        // Arrange / Act / Assert
        Assert.Throws<ValidationDomainException>(() =>
            new Drug(code, name, ingredient, unit, 1000m, 10));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-500)]
    public void Drug_Constructor_WithNonPositiveListPrice_ThrowsValidationDomainException(decimal price)
    {
        Assert.Throws<ValidationDomainException>(() =>
            new Drug("TH-001", "Drug A", "Ingredient", "Viên", price, 10));
    }

    [Fact]
    public void Drug_Constructor_WithNegativeMinimumStock_ThrowsValidationDomainException()
    {
        Assert.Throws<ValidationDomainException>(() =>
            new Drug("TH-001", "Drug A", "Ingredient", "Viên", 1000m, -1));
    }

    [Theory]
    [InlineData(50, 50)]
    [InlineData(50, 20)]
    [InlineData(50, 0)]
    public void Drug_Constructor_WithInvalidMaximumStock_ThrowsValidationDomainException(int minStock, int maxStock)
    {
        Assert.Throws<ValidationDomainException>(() =>
            new Drug("TH-001", "Drug A", "Ingredient", "Viên", 1000m, minStock, maximumStockLevel: maxStock));
    }

    [Fact]
    public void Drug_Constructor_WithBarcodeExceeding50Chars_ThrowsValidationDomainException()
    {
        // Arrange
        var tooLongBarcode = new string('9', 51);

        // Act / Assert
        Assert.Throws<ValidationDomainException>(() =>
            new Drug("TH-001", "Drug A", "Ingredient", "Viên", 1000m, 10, barcode: tooLongBarcode));
    }

    [Fact]
    public void Drug_UpdateDetailsAndLifecycle_UpdatesFieldsAndTimestamps()
    {
        // Arrange
        var drug = CreateValidDrug();
        var updatedAt = FixedNow.AddHours(2);

        // Act
        drug.UpdateDetails(
            drugName: "Paracetamol Extra",
            activeIngredient: "Paracetamol + Caffeine",
            unit: "Viên",
            now: updatedAt,
            storageCondition: "Mát 15–25°C",
            isReturnable: false,
            barcode: "8930000000001",
            registrationNumber: "VD-99999-26",
            dosageForm: "Viên bao phim",
            concentration: "500mg/65mg",
            manufacturer: "Imexpharm",
            isPrescriptionDrug: true,
            storageLocation: "Tủ Rx-02");
        drug.ChangeListedPrice(2500m, updatedAt);
        drug.UpdateMinimumStockThreshold(100, updatedAt);
        drug.UpdateMaximumStockThreshold(800, updatedAt);
        drug.Deactivate(updatedAt);

        // Assert
        Assert.Equal("Paracetamol Extra", drug.DrugName);
        Assert.Equal("Paracetamol + Caffeine", drug.ActiveIngredient);
        Assert.Equal("Mát 15–25°C", drug.StorageCondition);
        Assert.False(drug.IsReturnable);
        Assert.True(drug.IsPrescriptionDrug);
        Assert.Equal("8930000000001", drug.Barcode);
        Assert.Equal("VD-99999-26", drug.RegistrationNumber);
        Assert.Equal("Tủ Rx-02", drug.StorageLocation);
        Assert.Equal(2500m, drug.ListPrice);
        Assert.Equal(100, drug.MinimumStockLevel);
        Assert.Equal(800, drug.MaximumStockLevel);
        Assert.False(drug.IsActive);

        drug.Activate(updatedAt.AddMinutes(5));
        Assert.True(drug.IsActive);
    }

    [Fact]
    public void Drug_UpdateMinimumThresholdAboveMaximum_ThrowsValidationDomainException()
    {
        // Arrange
        var drug = CreateValidDrug(minStock: 20, maxStock: 100);

        // Act / Assert
        Assert.Throws<ValidationDomainException>(() =>
            drug.UpdateMinimumStockThreshold(100, FixedNow.AddMinutes(5)));
    }

    [Theory]
    [InlineData(0, "Hộp", 10, 15000, false)]
    [InlineData(1, "   ", 10, 15000, false)]
    [InlineData(1, "Hộp", 0, 15000, false)]
    [InlineData(1, "Hộp", 10, 15000, true)]
    [InlineData(1, "Hộp", 10, 0, false)]
    [InlineData(1, "Hộp", 10, -100, false)]
    public void DrugUnitConversion_Constructor_WithInvalidArguments_ThrowsValidationDomainException(
        int drugId,
        string unitName,
        int factor,
        decimal price,
        bool isBaseUnit)
    {
        Assert.Throws<ValidationDomainException>(() =>
            new DrugUnitConversion(drugId, unitName, factor, price, isBaseUnit));
    }

    [Fact]
    public void DrugUnitConversion_Constructor_WithUnitNameOver30Chars_ThrowsValidationDomainException()
    {
        var longName = new string('U', 31);
        Assert.Throws<ValidationDomainException>(() =>
            new DrugUnitConversion(1, longName, 1, 1000m, true));
    }

    [Fact]
    public void DrugUnitConversion_Constructor_WithValidBaseAndPackUnits_Succeeds()
    {
        var baseUnit = new DrugUnitConversion(1, " Viên ", 1, 1500m, isBaseUnit: true, sortOrder: 0);
        var packUnit = new DrugUnitConversion(1, "Hộp", 100, 140000m, isBaseUnit: false, sortOrder: 1);

        Assert.Equal("Viên", baseUnit.UnitName);
        Assert.True(baseUnit.IsBaseUnit);
        Assert.Equal(100, packUnit.ConversionFactor);
        Assert.Equal(140000m, packUnit.SellingPrice);
    }

    [Fact]
    public void CatalogService_CreateDrug_WithDuplicateCode_ThrowsBusinessRuleException()
    {
        // Arrange
        var drug = CreateValidDrug();
        var drugRepo = new Mock<IDrugRepository>();
        drugRepo.Setup(r => r.GetByCode(drug.DrugCode, null)).Returns(drug);

        var service = CreateService(drugRepo: drugRepo);

        // Act / Assert
        Assert.Throws<BusinessRuleException>(() => service.CreateDrug(drug));
        drugRepo.Verify(r => r.Add(It.IsAny<Drug>(), It.IsAny<IUnitOfWork?>()), Times.Never);
    }

    [Fact]
    public void CatalogService_CreateDrug_WithDuplicateBarcode_ThrowsBusinessRuleException()
    {
        // Arrange
        var drug = CreateValidDrug();
        var drugRepo = new Mock<IDrugRepository>();
        drugRepo.Setup(r => r.GetByCode(drug.DrugCode, null)).Returns((Drug?)null);
        drugRepo.Setup(r => r.GetByBarcode(drug.Barcode!, null)).Returns(CreateValidDrug(id: 2, code: "TH-002"));

        var service = CreateService(drugRepo: drugRepo);

        // Act / Assert
        Assert.Throws<BusinessRuleException>(() => service.CreateDrug(drug));
    }

    [Fact]
    public void CatalogService_CreateDrug_AsPharmacist_ThrowsUnauthorizedAccessDomainException()
    {
        // Arrange
        var service = CreateService(userContext: CreateUserMock(UserRole.Pharmacist));

        // Act / Assert
        Assert.Throws<UnauthorizedAccessDomainException>(() => service.CreateDrug(CreateValidDrug()));
    }

    [Fact]
    public void CatalogService_UpdateDrug_WithBarcodeAssignedToAnotherDrug_ThrowsBusinessRuleException()
    {
        // Arrange
        var existing = CreateValidDrug(id: 1, code: "TH-001", barcode: "8931111111111");
        var other = CreateValidDrug(id: 2, code: "TH-002", barcode: "8932222222222");
        var drugRepo = new Mock<IDrugRepository>();
        drugRepo.Setup(r => r.GetById(1, null)).Returns(existing);
        drugRepo.Setup(r => r.GetByBarcode("8932222222222", null)).Returns(other);

        var service = CreateService(drugRepo: drugRepo);

        // Act / Assert
        Assert.Throws<BusinessRuleException>(() =>
            service.UpdateDrug(
                drugId: 1,
                drugName: "Paracetamol",
                activeIngredient: "Paracetamol",
                unit: "Viên",
                listPrice: 2000m,
                minimumStockLevel: 50,
                barcode: "8932222222222"));
    }

    [Fact]
    public void CatalogService_UpdateDrug_PreservesOrClearsMaxStockBasedOnNewMinimum()
    {
        // Arrange
        var existing = CreateValidDrug(id: 1, minStock: 50, maxStock: 100);
        var drugRepo = new Mock<IDrugRepository>();
        drugRepo.Setup(r => r.GetById(1, null)).Returns(existing);
        drugRepo.Setup(r => r.GetByBarcode(It.IsAny<string>(), null)).Returns((Drug?)null);

        var service = CreateService(drugRepo: drugRepo);

        // Act — raising minimum above old maximum (100) without specifying new max clears MaximumStockLevel
        service.UpdateDrug(
            drugId: 1,
            drugName: "Paracetamol 500mg",
            activeIngredient: "Paracetamol",
            unit: "Viên",
            listPrice: 2000m,
            minimumStockLevel: 120,
            barcode: existing.Barcode,
            maximumStockLevel: null);

        // Assert
        Assert.Equal(120, existing.MinimumStockLevel);
        Assert.Null(existing.MaximumStockLevel);
        drugRepo.Verify(r => r.Update(existing, null), Times.Once);
    }

    [Fact]
    public void CatalogService_SaveDrugUnitConversions_WithDuplicateUnitName_ThrowsValidationDomainException()
    {
        // Arrange
        var drug = CreateValidDrug(id: 5);
        var drugRepo = new Mock<IDrugRepository>();
        drugRepo.Setup(r => r.GetById(5, null)).Returns(drug);
        var convRepo = new Mock<IDrugUnitConversionRepository>();

        var service = CreateService(drugRepo: drugRepo, conversionRepo: convRepo);
        var duplicates = new List<DrugUnitConversion>
        {
            new(5, "Viên", 1, 1500m, isBaseUnit: true),
            new(5, "viên", 10, 14000m, isBaseUnit: false),
        };

        // Act / Assert
        Assert.Throws<ValidationDomainException>(() => service.SaveDrugUnitConversions(5, duplicates));
    }

    [Fact]
    public void CatalogService_SaveDrugUnitConversions_CommitsTransactionAndReturnsSavedItems()
    {
        // Arrange
        var drug = CreateValidDrug(id: 5);
        var drugRepo = new Mock<IDrugRepository>();
        drugRepo.Setup(r => r.GetById(5, null)).Returns(drug);

        var saved = new List<DrugUnitConversion>
        {
            new(5, "Viên", 1, 1500m, isBaseUnit: true, sortOrder: 0),
            new(5, "Vỉ", 10, 14000m, isBaseUnit: false, sortOrder: 1),
        };
        var convRepo = new Mock<IDrugUnitConversionRepository>();
        convRepo.Setup(r => r.GetByDrugId(5, null)).Returns(saved);

        var uow = new Mock<IUnitOfWork>();
        var service = CreateService(drugRepo: drugRepo, conversionRepo: convRepo, uow: uow);

        // Act
        var result = service.SaveDrugUnitConversions(5, saved);

        // Assert
        Assert.Equal(2, result.Count);
        uow.Verify(u => u.BeginTransaction(), Times.Once);
        uow.Verify(u => u.Commit(), Times.Once);
        uow.Verify(u => u.Rollback(), Times.Never);
        convRepo.Verify(r => r.ReplaceForDrug(5, It.Is<IReadOnlyList<DrugUnitConversion>>(l => l.Count == 2), uow.Object), Times.Once);
    }

    [Fact]
    public void CatalogService_SaveDrugUnitConversions_OnRepositoryFailure_RollsBackTransaction()
    {
        // Arrange
        var drug = CreateValidDrug(id: 5);
        var drugRepo = new Mock<IDrugRepository>();
        drugRepo.Setup(r => r.GetById(5, null)).Returns(drug);

        var convRepo = new Mock<IDrugUnitConversionRepository>();
        convRepo
            .Setup(r => r.ReplaceForDrug(5, It.IsAny<IReadOnlyList<DrugUnitConversion>>(), It.IsAny<IUnitOfWork?>()))
            .Throws(new InvalidOperationException("DB failure"));

        var uow = new Mock<IUnitOfWork>();
        var service = CreateService(drugRepo: drugRepo, conversionRepo: convRepo, uow: uow);
        var items = new List<DrugUnitConversion> { new(5, "Viên", 1, 1500m, isBaseUnit: true) };

        // Act / Assert
        Assert.Throws<InvalidOperationException>(() => service.SaveDrugUnitConversions(5, items));
        uow.Verify(u => u.BeginTransaction(), Times.Once);
        uow.Verify(u => u.Rollback(), Times.Once);
        uow.Verify(u => u.Commit(), Times.Never);
    }

    [Fact]
    public void CatalogService_SupplierWorkflows_HandleDuplicateCodeUpdateAndActiveToggle()
    {
        // Arrange
        var supplier = CreateValidSupplier(id: 7);
        var supplierRepo = new Mock<ISupplierRepository>();
        supplierRepo.Setup(r => r.GetByCode("NCC-001", null)).Returns(supplier);
        supplierRepo.Setup(r => r.GetById(7, null)).Returns(supplier);

        var drug = CreateValidDrug(id: 3);
        var drugRepo = new Mock<IDrugRepository>();
        drugRepo.Setup(r => r.GetById(3, null)).Returns(drug);

        var service = CreateService(drugRepo: drugRepo, supplierRepo: supplierRepo);

        // Act / Assert — duplicate code rejected
        Assert.Throws<BusinessRuleException>(() => service.CreateSupplier(supplier));

        // Update profile
        service.UpdateSupplier(7, "DHG Updated", "1800156801", "0909123456", "new@dhg.vn", "TP.HCM", "Trần B", 45);
        Assert.Equal("DHG Updated", supplier.SupplierName);
        Assert.Equal(45, supplier.PaymentTermDays);

        // Toggle supplier & drug active states
        service.SetSupplierActiveState(7, false);
        Assert.False(supplier.IsActive);
        service.SetSupplierActiveState(7, true);
        Assert.True(supplier.IsActive);

        service.SetDrugActiveState(3, false);
        Assert.False(drug.IsActive);
        service.SetDrugActiveState(3, true);
        Assert.True(drug.IsActive);
    }

    [Fact]
    public void CatalogService_SearchDrugs_ReturnsEmptyConversionsWhenRepoNotConfigured()
    {
        // Arrange
        var expected = new List<DrugSummaryDto>
        {
            new(
                DrugId: 1,
                DrugCode: "TH-001",
                DrugName: "Paracetamol",
                ActiveIngredient: "Paracetamol",
                Unit: "Viên",
                ListPrice: 1500m,
                TotalAvailableStock: 100,
                MinimumStockLevel: 50,
                IsActive: true),
        };
        var drugRepo = new Mock<IDrugRepository>();
        drugRepo.Setup(r => r.Search("para", false, false, null, null, null)).Returns(expected);

        var service = CreateService(drugRepo: drugRepo);

        // Act
        var drugs = service.SearchDrugs("para");
        var convSingle = service.GetDrugUnitConversions(1);
        var convAll = service.GetAllDrugUnitConversions();

        // Assert
        Assert.Single(drugs);
        Assert.Empty(convSingle);
        Assert.Empty(convAll);
    }
}
