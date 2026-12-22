using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using be.Infrastructure.Persistence.Generated.Models;

namespace be.Infrastructure.Persistence.Generated;

public partial class InventoryDbContext : DbContext
{
    public InventoryDbContext(DbContextOptions<InventoryDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<AuditLog> AuditLogs { get; set; }

    public virtual DbSet<ChatMessage> ChatMessages { get; set; }

    public virtual DbSet<ChatSession> ChatSessions { get; set; }

    public virtual DbSet<IdempotencyKey> IdempotencyKeys { get; set; }

    public virtual DbSet<ImportUpload> ImportUploads { get; set; }

    public virtual DbSet<ImportValidationError> ImportValidationErrors { get; set; }

    public virtual DbSet<Issue> Issues { get; set; }

    public virtual DbSet<IssueLine> IssueLines { get; set; }

    public virtual DbSet<LotProduct> LotProducts { get; set; }

    public virtual DbSet<MenuCategory> MenuCategories { get; set; }

    public virtual DbSet<MenuItem> MenuItems { get; set; }

    public virtual DbSet<MenuItemRecipe> MenuItemRecipes { get; set; }

    public virtual DbSet<MenuItemSize> MenuItemSizes { get; set; }

    public virtual DbSet<MenuOption> MenuOptions { get; set; }

    public virtual DbSet<MenuOptionRecipe> MenuOptionRecipes { get; set; }

    public virtual DbSet<MenuSize> MenuSizes { get; set; }

    public virtual DbSet<OptionGroup> OptionGroups { get; set; }

    public virtual DbSet<Permission> Permissions { get; set; }

    public virtual DbSet<Product> Products { get; set; }

    public virtual DbSet<Receipt> Receipts { get; set; }

    public virtual DbSet<ReceiptBatch> ReceiptBatches { get; set; }

    public virtual DbSet<ReceiptLot> ReceiptLots { get; set; }

    public virtual DbSet<Role> Roles { get; set; }

    public virtual DbSet<StockBalance> StockBalances { get; set; }

    public virtual DbSet<StockMovement> StockMovements { get; set; }

    public virtual DbSet<User> Users { get; set; }

    public virtual DbSet<VwAuthUser> VwAuthUsers { get; set; }

    public virtual DbSet<VwInventoryIssue> VwInventoryIssues { get; set; }

    public virtual DbSet<VwInventoryProduct> VwInventoryProducts { get; set; }

    public virtual DbSet<VwInventoryReceipt> VwInventoryReceipts { get; set; }

    public virtual DbSet<VwInventoryStock> VwInventoryStocks { get; set; }

    public virtual DbSet<VwMenuItem> VwMenuItems { get; set; }

    public virtual DbSet<VwMenuItemOption> VwMenuItemOptions { get; set; }

    public virtual DbSet<VwMenuItemSize> VwMenuItemSizes { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.Property(e => e.Id).HasDefaultValueSql("(newid())");
            entity.Property(e => e.Action).HasMaxLength(100);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysdatetimeoffset())");
            entity.Property(e => e.EntityType).HasMaxLength(100);
            entity.Property(e => e.Result).HasMaxLength(100);

            entity.HasOne(d => d.User).WithMany(p => p.AuditLogs)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__AuditLogs__UserI__2EDAF651");
        });

        modelBuilder.Entity<ChatMessage>(entity =>
        {
            entity.Property(e => e.Id).HasDefaultValueSql("(newid())");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysdatetimeoffset())");
            entity.Property(e => e.Role).HasMaxLength(20);

            entity.HasOne(d => d.ChatSession).WithMany(p => p.ChatMessages)
                .HasForeignKey(d => d.ChatSessionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__ChatMessa__ChatS__1EA48E88");
        });

        modelBuilder.Entity<ChatSession>(entity =>
        {
            entity.Property(e => e.Id).HasDefaultValueSql("(newid())");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysdatetimeoffset())");
            entity.Property(e => e.Title).HasMaxLength(200);
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("(sysdatetimeoffset())");

            entity.HasOne(d => d.User).WithMany(p => p.ChatSessions)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__ChatSessi__UserI__18EBB532");
        });

        modelBuilder.Entity<IdempotencyKey>(entity =>
        {
            entity.HasKey(e => new { e.UserId, e.Operation, e.Key });

            entity.Property(e => e.Operation).HasMaxLength(100);
            entity.Property(e => e.Key).HasMaxLength(128);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysdatetimeoffset())");
            entity.Property(e => e.RequestHash)
                .HasMaxLength(64)
                .IsUnicode(false);
            entity.Property(e => e.ResultReference).HasMaxLength(200);

            entity.HasOne(d => d.User).WithMany(p => p.IdempotencyKeys)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Idempoten__UserI__32AB8735");
        });

        modelBuilder.Entity<ImportUpload>(entity =>
        {
            entity.HasIndex(e => e.ReceiptBatchId, "IX_ImportUploads_ReceiptBatchId");

            entity.Property(e => e.Id).HasDefaultValueSql("(newid())");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysdatetimeoffset())");
            entity.Property(e => e.FileHash)
                .HasMaxLength(64)
                .IsUnicode(false);
            entity.Property(e => e.OriginalName).HasMaxLength(260);
            entity.Property(e => e.Status).HasMaxLength(30);
            entity.Property(e => e.StorageKey).HasMaxLength(500);

            entity.HasOne(d => d.ChatSession).WithMany(p => p.ImportUploads)
                .HasForeignKey(d => d.ChatSessionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__ImportUpl__ChatS__245D67DE");

            entity.HasOne(d => d.ReceiptBatch).WithMany(p => p.ImportUploads)
                .HasForeignKey(d => d.ReceiptBatchId)
                .HasConstraintName("FK__ImportUpl__Recei__2645B050");

            entity.HasOne(d => d.UploadedByUser).WithMany(p => p.ImportUploads)
                .HasForeignKey(d => d.UploadedByUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__ImportUpl__Uploa__25518C17");
        });

        modelBuilder.Entity<ImportValidationError>(entity =>
        {
            entity.Property(e => e.Id).HasDefaultValueSql("(newid())");
            entity.Property(e => e.ColumnName).HasMaxLength(128);
            entity.Property(e => e.Message).HasMaxLength(1000);
            entity.Property(e => e.SheetName).HasMaxLength(128);

            entity.HasOne(d => d.ImportUpload).WithMany(p => p.ImportValidationErrors)
                .HasForeignKey(d => d.ImportUploadId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__ImportVal__Impor__2B0A656D");
        });

        modelBuilder.Entity<Issue>(entity =>
        {
            entity.HasIndex(e => e.IssueNo, "UQ__Issues__6C86CFF7688A1E08").IsUnique();

            entity.Property(e => e.Id).HasDefaultValueSql("(newid())");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysdatetimeoffset())");
            entity.Property(e => e.IssueNo).HasMaxLength(50);
            entity.Property(e => e.Note).HasMaxLength(1000);
            entity.Property(e => e.Recipient).HasMaxLength(200);
            entity.Property(e => e.Status).HasMaxLength(20);

            entity.HasOne(d => d.CreatedByUser).WithMany(p => p.Issues)
                .HasForeignKey(d => d.CreatedByUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Issues__CreatedB__03F0984C");
        });

        modelBuilder.Entity<IssueLine>(entity =>
        {
            entity.HasIndex(e => new { e.Id, e.LotProductId }, "UQ_IssueLines_Id_LotProduct").IsUnique();

            entity.HasIndex(e => new { e.IssueId, e.LotProductId }, "UQ_IssueLines_Issue_LotProduct").IsUnique();

            entity.Property(e => e.Id).HasDefaultValueSql("(newid())");
            entity.Property(e => e.Quantity).HasColumnType("decimal(18, 3)");

            entity.HasOne(d => d.Issue).WithMany(p => p.IssueLines)
                .HasForeignKey(d => d.IssueId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__IssueLine__Issue__0B91BA14");

            entity.HasOne(d => d.LotProduct).WithMany(p => p.IssueLines)
                .HasForeignKey(d => d.LotProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__IssueLine__LotPr__0C85DE4D");
        });

        modelBuilder.Entity<LotProduct>(entity =>
        {
            entity.HasIndex(e => e.ProductId, "IX_LotProducts_ProductId");

            entity.HasIndex(e => new { e.ReceiptLotId, e.ProductId }, "UQ_LotProducts_Lot_Product").IsUnique();

            entity.Property(e => e.Id).HasDefaultValueSql("(newid())");
            entity.Property(e => e.ReceivedQuantity).HasColumnType("decimal(18, 3)");
            entity.Property(e => e.Unit).HasMaxLength(50);

            entity.HasOne(d => d.Product).WithMany(p => p.LotProducts)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__LotProduc__Produ__778AC167");

            entity.HasOne(d => d.ReceiptLot).WithMany(p => p.LotProducts)
                .HasForeignKey(d => d.ReceiptLotId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__LotProduc__Recei__76969D2E");
        });

        modelBuilder.Entity<MenuCategory>(entity =>
        {
            entity.HasIndex(e => e.Name, "UQ_MenuCategories_Name").IsUnique();

            entity.Property(e => e.Id).HasDefaultValueSql("(newid())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Name).HasMaxLength(200);
        });

        modelBuilder.Entity<MenuItem>(entity =>
        {
            entity.HasIndex(e => e.Code, "UQ__MenuItem__A25C5AA7C641D217").IsUnique();

            entity.Property(e => e.Id).HasDefaultValueSql("(newid())");
            entity.Property(e => e.Code).HasMaxLength(50);
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Name).HasMaxLength(200);

            entity.HasOne(d => d.MenuCategory).WithMany(p => p.MenuItems)
                .HasForeignKey(d => d.MenuCategoryId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__MenuItems__MenuC__42E1EEFE");

            entity.HasMany(d => d.OptionGroups).WithMany(p => p.MenuItems)
                .UsingEntity<Dictionary<string, object>>(
                    "MenuItemOptionGroup",
                    r => r.HasOne<OptionGroup>().WithMany()
                        .HasForeignKey("OptionGroupId")
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK__MenuItemO__Optio__6442E2C9"),
                    l => l.HasOne<MenuItem>().WithMany()
                        .HasForeignKey("MenuItemId")
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK__MenuItemO__MenuI__634EBE90"),
                    j =>
                    {
                        j.HasKey("MenuItemId", "OptionGroupId");
                        j.ToTable("MenuItemOptionGroups");
                    });
        });

        modelBuilder.Entity<MenuItemRecipe>(entity =>
        {
            entity.HasKey(e => new { e.MenuItemSizeId, e.ProductId });

            entity.Property(e => e.Quantity).HasColumnType("decimal(18, 3)");

            entity.HasOne(d => d.MenuItemSize).WithMany(p => p.MenuItemRecipes)
                .HasForeignKey(d => d.MenuItemSizeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__MenuItemR__MenuI__671F4F74");

            entity.HasOne(d => d.Product).WithMany(p => p.MenuItemRecipes)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__MenuItemR__Produ__681373AD");
        });

        modelBuilder.Entity<MenuItemSize>(entity =>
        {
            entity.HasIndex(e => new { e.MenuItemId, e.MenuSizeId }, "UQ_MenuItemSizes_Item_Size").IsUnique();

            entity.Property(e => e.Id).HasDefaultValueSql("(newid())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Price).HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.MenuItem).WithMany(p => p.MenuItemSizes)
                .HasForeignKey(d => d.MenuItemId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__MenuItemS__MenuI__4E53A1AA");

            entity.HasOne(d => d.MenuSize).WithMany(p => p.MenuItemSizes)
                .HasForeignKey(d => d.MenuSizeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__MenuItemS__MenuS__4F47C5E3");
        });

        modelBuilder.Entity<MenuOption>(entity =>
        {
            entity.HasIndex(e => new { e.OptionGroupId, e.Name }, "UQ_MenuOptions_Group_Name").IsUnique();

            entity.Property(e => e.Id).HasDefaultValueSql("(newid())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Name).HasMaxLength(100);
            entity.Property(e => e.PriceAdjustment).HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.OptionGroup).WithMany(p => p.MenuOptions)
                .HasForeignKey(d => d.OptionGroupId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__MenuOptio__Optio__5D95E53A");
        });

        modelBuilder.Entity<MenuOptionRecipe>(entity =>
        {
            entity.HasKey(e => new { e.MenuOptionId, e.ProductId });

            entity.Property(e => e.Quantity).HasColumnType("decimal(18, 3)");

            entity.HasOne(d => d.MenuOption).WithMany(p => p.MenuOptionRecipes)
                .HasForeignKey(d => d.MenuOptionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__MenuOptio__MenuO__6BE40491");

            entity.HasOne(d => d.Product).WithMany(p => p.MenuOptionRecipes)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__MenuOptio__Produ__6CD828CA");
        });

        modelBuilder.Entity<MenuSize>(entity =>
        {
            entity.HasIndex(e => e.Code, "UQ__MenuSize__A25C5AA7A14D03E1").IsUnique();

            entity.Property(e => e.Id).HasDefaultValueSql("(newid())");
            entity.Property(e => e.Code).HasMaxLength(50);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Name).HasMaxLength(100);
        });

        modelBuilder.Entity<OptionGroup>(entity =>
        {
            entity.HasIndex(e => e.Name, "UQ__OptionGr__737584F680706B1D").IsUnique();

            entity.Property(e => e.Id).HasDefaultValueSql("(newid())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Name).HasMaxLength(100);
        });

        modelBuilder.Entity<Permission>(entity =>
        {
            entity.HasIndex(e => e.Code, "UQ_Permissions_Code").IsUnique();

            entity.Property(e => e.Id).HasDefaultValueSql("(newid())");
            entity.Property(e => e.Code).HasMaxLength(100);
            entity.Property(e => e.Name).HasMaxLength(200);
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasIndex(e => e.Sku, "UQ__Products__CA1FD3C582B94DB9").IsUnique();

            entity.Property(e => e.Id).HasDefaultValueSql("(newid())");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysdatetimeoffset())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.MinStock).HasColumnType("decimal(18, 3)");
            entity.Property(e => e.Name).HasMaxLength(200);
            entity.Property(e => e.Sku).HasMaxLength(100);
            entity.Property(e => e.Unit).HasMaxLength(50);
        });

        modelBuilder.Entity<Receipt>(entity =>
        {
            entity.HasIndex(e => e.ReceiptNo, "UQ__Receipts__CC0B72A62D988E8E").IsUnique();

            entity.Property(e => e.Id).HasDefaultValueSql("(newid())");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysdatetimeoffset())");
            entity.Property(e => e.Note).HasMaxLength(1000);
            entity.Property(e => e.ReceiptNo).HasMaxLength(50);
            entity.Property(e => e.Status).HasMaxLength(20);
            entity.Property(e => e.SupplierName).HasMaxLength(200);

            entity.HasOne(d => d.CreatedByUser).WithMany(p => p.Receipts)
                .HasForeignKey(d => d.CreatedByUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Receipts__Create__628FA481");
        });

        modelBuilder.Entity<ReceiptBatch>(entity =>
        {
            entity.HasIndex(e => new { e.ReceiptId, e.BatchNo }, "UQ_ReceiptBatches_ReceiptId_BatchNo").IsUnique();

            entity.Property(e => e.Id).HasDefaultValueSql("(newid())");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysdatetimeoffset())");
            entity.Property(e => e.Status).HasMaxLength(20);

            entity.HasOne(d => d.CreatedByUser).WithMany(p => p.ReceiptBatches)
                .HasForeignKey(d => d.CreatedByUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__ReceiptBa__Creat__6B24EA82");

            entity.HasOne(d => d.Receipt).WithMany(p => p.ReceiptBatches)
                .HasForeignKey(d => d.ReceiptId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__ReceiptBa__Recei__68487DD7");
        });

        modelBuilder.Entity<ReceiptLot>(entity =>
        {
            entity.HasIndex(e => new { e.ReceiptBatchId, e.LotCode }, "UQ_ReceiptLots_Batch_LotCode").IsUnique();

            entity.Property(e => e.Id).HasDefaultValueSql("(newid())");
            entity.Property(e => e.LotCode).HasMaxLength(100);
            entity.Property(e => e.Note).HasMaxLength(500);

            entity.HasOne(d => d.ReceiptBatch).WithMany(p => p.ReceiptLots)
                .HasForeignKey(d => d.ReceiptBatchId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__ReceiptLo__Recei__71D1E811");
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasIndex(e => e.Code, "UQ__Roles__A25C5AA70CAD0A47").IsUnique();

            entity.Property(e => e.Id).HasDefaultValueSql("(newid())");
            entity.Property(e => e.Code).HasMaxLength(50);
            entity.Property(e => e.Name).HasMaxLength(100);

            entity.HasMany(d => d.Permissions).WithMany(p => p.Roles)
                .UsingEntity<Dictionary<string, object>>(
                    "RolePermission",
                    r => r.HasOne<Permission>().WithMany()
                        .HasForeignKey("PermissionId")
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK__RolePermi__Permi__336AA144"),
                    l => l.HasOne<Role>().WithMany()
                        .HasForeignKey("RoleId")
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK__RolePermi__RoleI__32767D0B"),
                    j =>
                    {
                        j.HasKey("RoleId", "PermissionId");
                        j.ToTable("RolePermissions");
                    });
        });

        modelBuilder.Entity<StockBalance>(entity =>
        {
            entity.HasKey(e => e.LotProductId);

            entity.Property(e => e.LotProductId).ValueGeneratedNever();
            entity.Property(e => e.Quantity).HasColumnType("decimal(18, 3)");
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("(sysdatetimeoffset())");

            entity.HasOne(d => d.LotProduct).WithOne(p => p.StockBalance)
                .HasForeignKey<StockBalance>(d => d.LotProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__StockBala__LotPr__7C4F7684");
        });

        modelBuilder.Entity<StockMovement>(entity =>
        {
            entity.HasIndex(e => e.IssueLineId, "IX_StockMovements_IssueLine")
                .IsUnique()
                .HasFilter("([IssueLineId] IS NOT NULL)");

            entity.HasIndex(e => new { e.LotProductId, e.CreatedAt }, "IX_StockMovements_LotProductId_CreatedAt");

            entity.HasIndex(e => e.LotProductId, "IX_StockMovements_Receipt")
                .IsUnique()
                .HasFilter("([IssueLineId] IS NULL)");

            entity.Property(e => e.Id).HasDefaultValueSql("(newid())");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysdatetimeoffset())");
            entity.Property(e => e.QuantityDelta).HasColumnType("decimal(18, 3)");

            entity.HasOne(d => d.LotProduct).WithOne(p => p.StockMovement)
                .HasForeignKey<StockMovement>(d => d.LotProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__StockMove__LotPr__114A936A");

            entity.HasOne(d => d.IssueLine).WithMany(p => p.StockMovements)
                .HasPrincipalKey(p => new { p.Id, p.LotProductId })
                .HasForeignKey(d => new { d.IssueLineId, d.LotProductId })
                .HasConstraintName("FK_StockMovements_IssueLines");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasIndex(e => e.UserName, "UQ__Users__C9F2845654FE436B").IsUnique();

            entity.Property(e => e.Id).HasDefaultValueSql("(newid())");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysdatetimeoffset())");
            entity.Property(e => e.DisplayName).HasMaxLength(200);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.PasswordHash).HasMaxLength(512);
            entity.Property(e => e.UserName).HasMaxLength(100);

            entity.HasMany(d => d.Roles).WithMany(p => p.Users)
                .UsingEntity<Dictionary<string, object>>(
                    "UserRole",
                    r => r.HasOne<Role>().WithMany()
                        .HasForeignKey("RoleId")
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK__UserRoles__RoleI__5535A963"),
                    l => l.HasOne<User>().WithMany()
                        .HasForeignKey("UserId")
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK__UserRoles__UserI__5441852A"),
                    j =>
                    {
                        j.HasKey("UserId", "RoleId");
                        j.ToTable("UserRoles");
                    });
        });

        modelBuilder.Entity<VwAuthUser>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_AuthUsers");

            entity.Property(e => e.DisplayName).HasMaxLength(200);
            entity.Property(e => e.PasswordHash).HasMaxLength(512);
            entity.Property(e => e.UserName).HasMaxLength(100);
        });

        modelBuilder.Entity<VwInventoryIssue>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_InventoryIssues");

            entity.Property(e => e.IssueNo).HasMaxLength(50);
            entity.Property(e => e.LotCode).HasMaxLength(100);
            entity.Property(e => e.ProductName).HasMaxLength(200);
            entity.Property(e => e.Quantity).HasColumnType("decimal(18, 3)");
            entity.Property(e => e.Recipient).HasMaxLength(200);
            entity.Property(e => e.Sku).HasMaxLength(100);
            entity.Property(e => e.Status).HasMaxLength(20);
            entity.Property(e => e.Unit).HasMaxLength(50);
        });

        modelBuilder.Entity<VwInventoryProduct>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_InventoryProducts");

            entity.Property(e => e.MinStock).HasColumnType("decimal(18, 3)");
            entity.Property(e => e.Name).HasMaxLength(200);
            entity.Property(e => e.Sku).HasMaxLength(100);
            entity.Property(e => e.Unit).HasMaxLength(50);
        });

        modelBuilder.Entity<VwInventoryReceipt>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_InventoryReceipts");

            entity.Property(e => e.BatchStatus).HasMaxLength(20);
            entity.Property(e => e.LotCode).HasMaxLength(100);
            entity.Property(e => e.ProductName).HasMaxLength(200);
            entity.Property(e => e.ReceiptNo).HasMaxLength(50);
            entity.Property(e => e.ReceiptStatus).HasMaxLength(20);
            entity.Property(e => e.ReceivedQuantity).HasColumnType("decimal(18, 3)");
            entity.Property(e => e.Sku).HasMaxLength(100);
            entity.Property(e => e.SupplierName).HasMaxLength(200);
            entity.Property(e => e.Unit).HasMaxLength(50);
        });

        modelBuilder.Entity<VwInventoryStock>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_InventoryStock");

            entity.Property(e => e.LotCode).HasMaxLength(100);
            entity.Property(e => e.ProductName).HasMaxLength(200);
            entity.Property(e => e.Quantity).HasColumnType("decimal(18, 3)");
            entity.Property(e => e.Sku).HasMaxLength(100);
            entity.Property(e => e.Unit).HasMaxLength(50);
        });

        modelBuilder.Entity<VwMenuItem>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_MenuItems");

            entity.Property(e => e.CategoryName).HasMaxLength(200);
            entity.Property(e => e.Code).HasMaxLength(50);
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.Name).HasMaxLength(200);
        });

        modelBuilder.Entity<VwMenuItemOption>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_MenuItemOptions");

            entity.Property(e => e.GroupName).HasMaxLength(100);
            entity.Property(e => e.OptionName).HasMaxLength(100);
            entity.Property(e => e.PriceAdjustment).HasColumnType("decimal(18, 2)");
        });

        modelBuilder.Entity<VwMenuItemSize>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_MenuItemSizes");

            entity.Property(e => e.Code).HasMaxLength(50);
            entity.Property(e => e.Name).HasMaxLength(100);
            entity.Property(e => e.Price).HasColumnType("decimal(18, 2)");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
