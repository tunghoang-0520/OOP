using Moq;
using Pharmacy.Sales.Domain;
using Pharmacy.Sales.Repositories;
using Pharmacy.Sales.Services;
using Pharmacy.Shared.Contracts;
using Pharmacy.Shared.Contracts.Dtos;
using Pharmacy.Shared.Domain;
using Pharmacy.Shared.Exceptions;
using Pharmacy.Shared.Security;

namespace Pharmacy.UnitTests.Sales;

/// <summary>
/// Unit Tests AAA (100% độc lập SQL Server) kiểm chứng Đơn thuốc mẫu (BFD 2.5):
/// - PrescriptionTemplate &amp; PrescriptionTemplateItem validation, trùng DrugId khi ReplaceItems,
///   kiểm tra DrugId qua IInventoryQueryService.GetDrugInfo, trùng TemplateCode, RBAC.
/// </summary>
public sealed class DoctorAndPrescriptionTemplateTests
{
    private static CurrentUserContext CreateUserContext(UserRole role, int userId = 10)
    {
        var context = new CurrentUserContext();
        context.SetCurrentUser(userId, $"user_{role.ToString().ToLowerInvariant()}", $"Test {role}", role);
        return context;
    }

    private static DrugSummaryDto CreateDrugDto(int drugId, string drugCode = "TH001", string drugName = "Paracetamol 500mg")
        => new(
            DrugId: drugId,
            DrugCode: drugCode,
            DrugName: drugName,
            DrugGroupId: 1,
            ActiveIngredient: "Paracetamol",
            Unit: "Viên",
            ListPrice: 2_500m,
            MinimumStockLevel: 10,
            TotalAvailableStock: 100,
            IsActive: true);

    #region PrescriptionTemplate & PrescriptionTemplateService

    [Theory]
    [InlineData(0, "Uống 1 viên/lần")]
    [InlineData(-5, "Uống 1 viên/lần")]
    [InlineData(2, "")]
    [InlineData(2, "   ")]
    public void PrescriptionTemplateItem_InvalidQuantityOrDosageInstruction_ThrowsValidationDomainException(
        int quantity,
        string dosageInstruction)
    {
        Assert.Throws<ValidationDomainException>(() =>
            new PrescriptionTemplateItem(drugId: 1, quantity: quantity, dosageInstruction: dosageInstruction));
    }

    [Fact]
    public void PrescriptionTemplate_ReplaceItems_DuplicateDrugId_ThrowsValidationDomainException()
    {
        // Arrange
        var template = new PrescriptionTemplate(
            templateCode: "  dtm01 ",
            templateName: "Đơn cảm cúm",
            diagnosis: "Viêm đường hô hấp trên",
            notes: "Uống sau ăn",
            id: 5);

        Assert.Equal("DTM01", template.TemplateCode);

        var duplicateItems = new[]
        {
            new PrescriptionTemplateItem(drugId: 10, quantity: 6, dosageInstruction: "Sáng 1 viên, tối 1 viên"),
            new PrescriptionTemplateItem(drugId: 10, quantity: 4, dosageInstruction: "Uống khi sốt")
        };

        // Act & Assert
        Assert.Throws<ValidationDomainException>(() => template.ReplaceItems(duplicateItems));

        // Valid replacement attaches items to template Id
        var validItems = new[]
        {
            new PrescriptionTemplateItem(drugId: 10, quantity: 6, dosageInstruction: "Sáng 1 viên, tối 1 viên"),
            new PrescriptionTemplateItem(drugId: 11, quantity: 10, dosageInstruction: "Ngày 2 viên")
        };
        template.ReplaceItems(validItems);

        Assert.Equal(2, template.Items.Count);
        Assert.All(template.Items, item => Assert.Equal(5, item.PrescriptionTemplateId));
    }

    [Fact]
    public void PrescriptionTemplateService_Create_ValidatesDrugIdViaInventoryQuery_AndRejectsUnknownDrugOrDuplicateCode()
    {
        // Arrange 1 — Unknown DrugId bị từ chối bằng BusinessRuleException
        var templateRepoMock = new Mock<IPrescriptionTemplateRepository>(MockBehavior.Strict);
        templateRepoMock.Setup(r => r.GetByCode("DTM-UNKNOWN", null)).Returns((PrescriptionTemplate?)null);

        var inventoryQueryMock = new Mock<IInventoryQueryService>(MockBehavior.Strict);
        inventoryQueryMock.Setup(q => q.GetDrugInfo(999)).Returns((DrugSummaryDto?)null);

        var service = new PrescriptionTemplateService(
            templateRepoMock.Object,
            inventoryQueryMock.Object,
            CreateUserContext(UserRole.Pharmacist));

        var itemsWithUnknownDrug = new[]
        {
            new PrescriptionTemplateService.TemplateItemInput(999, 2, "Ngày 2 lần")
        };

        Assert.Throws<BusinessRuleException>(() =>
            service.Create("dtm-unknown", "Đơn test", null, null, itemsWithUnknownDrug));

        inventoryQueryMock.Verify(q => q.GetDrugInfo(999), Times.Once);
        templateRepoMock.Verify(r => r.Insert(It.IsAny<PrescriptionTemplate>(), null), Times.Never);

        // Arrange 2 — Duplicate TemplateCode bị từ chối bằng BusinessRuleException
        var existingTemplate = new PrescriptionTemplate("DTM-EXIST", "Đơn đã có", id: 1);
        templateRepoMock.Setup(r => r.GetByCode("DTM-EXIST", null)).Returns(existingTemplate);

        Assert.Throws<BusinessRuleException>(() =>
            service.Create(" dtm-exist ", "Đơn trùng mã", null, null,
                [new PrescriptionTemplateService.TemplateItemInput(1, 2, "Ngày 2 lần")]));

        templateRepoMock.Verify(r => r.Insert(It.IsAny<PrescriptionTemplate>(), null), Times.Never);

        // Arrange 3 — Valid Create gọi GetDrugInfo cho từng DrugId và điền thông tin thuốc
        templateRepoMock.Setup(r => r.GetByCode("DTM-OK", null)).Returns((PrescriptionTemplate?)null);
        templateRepoMock.Setup(r => r.Insert(It.IsAny<PrescriptionTemplate>(), null)).Returns(20);
        inventoryQueryMock.Setup(q => q.GetDrugInfo(1)).Returns(CreateDrugDto(1, "TH001", "Paracetamol 500mg"));
        inventoryQueryMock.Setup(q => q.GetDrugInfo(2)).Returns(CreateDrugDto(2, "TH002", "Vitamin C 500mg"));

        PrescriptionTemplate created = service.Create(
            " dtm-ok ",
            "Đơn hạ sốt",
            "Sốt siêu vi",
            "Uống nhiều nước",
            [
                new PrescriptionTemplateService.TemplateItemInput(1, 10, "Uống khi sốt > 38.5 độ"),
                new PrescriptionTemplateService.TemplateItemInput(2, 10, "Sáng 1 viên")
            ]);

        Assert.Equal("DTM-OK", created.TemplateCode);
        Assert.Equal(2, created.Items.Count);
        Assert.Equal("Paracetamol 500mg", created.Items[0].DrugName);
        Assert.Equal("Vitamin C 500mg", created.Items[1].DrugName);
        inventoryQueryMock.Verify(q => q.GetDrugInfo(1), Times.Once);
        inventoryQueryMock.Verify(q => q.GetDrugInfo(2), Times.Once);
        templateRepoMock.Verify(r => r.Insert(It.IsAny<PrescriptionTemplate>(), null), Times.Once);
    }

    [Fact]
    public void PrescriptionTemplateService_Rbac_BlocksWarehouseManager_AllowsAdminAndPharmacist()
    {
        // Arrange — WarehouseManager bị chặn trên Create / Update / SetActive
        var repoMock = new Mock<IPrescriptionTemplateRepository>(MockBehavior.Strict);
        var inventoryQueryMock = new Mock<IInventoryQueryService>(MockBehavior.Strict);
        var warehouseService = new PrescriptionTemplateService(
            repoMock.Object,
            inventoryQueryMock.Object,
            CreateUserContext(UserRole.WarehouseManager));

        var sampleItems = new[]
        {
            new PrescriptionTemplateService.TemplateItemInput(1, 5, "Ngày 1 viên")
        };

        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            warehouseService.Create("DTM-RBAC", "Test", null, null, sampleItems));
        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            warehouseService.Update(1, "Test Update", null, null, sampleItems));
        Assert.Throws<UnauthorizedAccessDomainException>(() =>
            warehouseService.SetActive(1, false));

        // Arrange & Act — Admin và Pharmacist thực hiện thành công
        var adminRepoMock = new Mock<IPrescriptionTemplateRepository>(MockBehavior.Strict);
        adminRepoMock.Setup(r => r.GetByCode("DTM-ADM", null)).Returns((PrescriptionTemplate?)null);
        adminRepoMock.Setup(r => r.Insert(It.IsAny<PrescriptionTemplate>(), null)).Returns(1);

        var adminInventoryMock = new Mock<IInventoryQueryService>(MockBehavior.Strict);
        adminInventoryMock.Setup(q => q.GetDrugInfo(1)).Returns(CreateDrugDto(1));

        var adminService = new PrescriptionTemplateService(
            adminRepoMock.Object,
            adminInventoryMock.Object,
            CreateUserContext(UserRole.Admin));

        PrescriptionTemplate adminCreated = adminService.Create("dtm-adm", "Đơn Admin", null, null, sampleItems);
        Assert.Equal("DTM-ADM", adminCreated.TemplateCode);

        var existing = new PrescriptionTemplate("DTM-PHM", "Đơn Dược sĩ", id: 2);
        var pharmacistRepoMock = new Mock<IPrescriptionTemplateRepository>(MockBehavior.Strict);
        pharmacistRepoMock.Setup(r => r.GetByCode("DTM-PHM", null)).Returns((PrescriptionTemplate?)null);
        pharmacistRepoMock.Setup(r => r.Insert(It.IsAny<PrescriptionTemplate>(), null)).Returns(2);
        pharmacistRepoMock.Setup(r => r.GetById(2, null)).Returns(existing);
        pharmacistRepoMock.Setup(r => r.Update(existing, null));

        var pharmacistInventoryMock = new Mock<IInventoryQueryService>(MockBehavior.Strict);
        pharmacistInventoryMock.Setup(q => q.GetDrugInfo(1)).Returns(CreateDrugDto(1));

        var pharmacistService = new PrescriptionTemplateService(
            pharmacistRepoMock.Object,
            pharmacistInventoryMock.Object,
            CreateUserContext(UserRole.Pharmacist));

        PrescriptionTemplate phmCreated = pharmacistService.Create("dtm-phm", "Đơn Dược sĩ", null, null, sampleItems);
        PrescriptionTemplate phmUpdated = pharmacistService.Update(2, "Đơn Dược sĩ v2", "Cảm", null, sampleItems);
        PrescriptionTemplate phmDeactivated = pharmacistService.SetActive(2, false);

        Assert.Equal("DTM-PHM", phmCreated.TemplateCode);
        Assert.Equal("Đơn Dược sĩ v2", phmUpdated.TemplateName);
        Assert.False(phmDeactivated.IsActive);
        pharmacistRepoMock.Verify(r => r.Update(existing, null), Times.Exactly(2));
    }

    #endregion
}
