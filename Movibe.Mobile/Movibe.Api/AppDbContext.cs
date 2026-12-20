using Microsoft.EntityFrameworkCore;

namespace Movibe.Api
{
    public class AppDbContext : DbContext  //c# kodu ile postresql arasındaki bağlantıyı yöneten sınıf
                                           //rating tek bir puan kaydını temsil eder
                                           //appdbcontext ise kayıtları koddan bulabilmeyi ekelem ve güncellemeyei sağlar
    {
        public AppDbContext(DbContextOptions<AppDbContext> options): base(options) //constr
        {
        }

        public DbSet<Rating> Ratings => Set<Rating>(); //puan kayıtlaına ulaşılan yer
        public DbSet<Watchlist> Watchlists => Set<Watchlist>();
        public DbSet<WatchlistItem> WatchlistItems => Set<WatchlistItem>();
        public DbSet<User> Users => Set<User>();
        public DbSet<UserPreference> UserPreferences => Set<UserPreference>();
        public DbSet<Friendship> Friendships => Set<Friendship>(); //arkadaşlık istekleri ve arkadaşlıklar
        public DbSet<MovieSuggestion> MovieSuggestions => Set<MovieSuggestion>(); //arkadaşlar arası film tavsiyeleri
        public DbSet<UserBlock> UserBlocks => Set<UserBlock>(); //kullanıcı engellemeleri



        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Rating>().HasKey(rating => new { rating.UserId, rating.TmdbId });
            modelBuilder.Entity<WatchlistItem>().HasKey(item => new { item.WatchlistId, item.TmdbId });

            modelBuilder.Entity<WatchlistItem>()
                .HasOne<Watchlist>()
                .WithMany()
                .HasForeignKey(item => item.WatchlistId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<User>()
                .HasKey(user => user.UserId);

            modelBuilder.Entity<User>()
                .HasIndex(user => user.Email)
                .IsUnique();

            modelBuilder.Entity<User>()
                .HasIndex(user => user.Username)
                .IsUnique();

            modelBuilder.Entity<UserPreference>()
                .HasKey(preference => new { preference.UserId, preference.GenreId });

            modelBuilder.Entity<UserPreference>()
                .HasOne<User>()
                .WithMany()
                .HasForeignKey(preference => preference.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            ConfigureSocialTables(modelBuilder);
        }

        //Sosyal Sistem tabloları: aynı User tablosuna iki FK olduğu için tüm ilişkiler Restrict
        private static void ConfigureSocialTables(ModelBuilder modelBuilder)
        {
            //Friendship: aynı yönde tek satır; reddedilen istek aynı satır güncellenerek yeniden gönderilir,
            //çıkarma/engellemede satır fiziksel silinir. Ters yönlü tekrar kontrolü serviste yapılır.
            modelBuilder.Entity<Friendship>(friendship =>
            {
                friendship.HasKey(f => f.Id);

                friendship.HasIndex(f => new { f.SenderUserId, f.RecipientUserId })
                    .IsUnique();

                friendship.ToTable(table => table.HasCheckConstraint(
                    "CK_Friendships_NotSelf", "\"SenderUserId\" <> \"RecipientUserId\""));

                friendship.HasOne<User>()
                    .WithMany()
                    .HasForeignKey(f => f.SenderUserId)
                    .OnDelete(DeleteBehavior.Restrict);

                friendship.HasOne<User>()
                    .WithMany()
                    .HasForeignKey(f => f.RecipientUserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            //MovieSuggestion: aynı film aynı arkadaşa bir kez tavsiye edilebilir (409 Conflict)
            modelBuilder.Entity<MovieSuggestion>(suggestion =>
            {
                suggestion.HasKey(s => s.Id);

                suggestion.Property(s => s.Message)
                    .HasMaxLength(250);

                suggestion.HasIndex(s => new { s.SenderUserId, s.RecipientUserId, s.TmdbId })
                    .IsUnique();

                suggestion.ToTable(table => table.HasCheckConstraint(
                    "CK_MovieSuggestions_NotSelf", "\"SenderUserId\" <> \"RecipientUserId\""));

                suggestion.HasOne<User>()
                    .WithMany()
                    .HasForeignKey(s => s.SenderUserId)
                    .OnDelete(DeleteBehavior.Restrict);

                suggestion.HasOne<User>()
                    .WithMany()
                    .HasForeignKey(s => s.RecipientUserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            //UserBlock: aynı kişi aynı kişiyi bir kez engelleyebilir (birleşik anahtar)
            modelBuilder.Entity<UserBlock>(block =>
            {
                block.HasKey(b => new { b.BlockerUserId, b.BlockedUserId });

                block.ToTable(table => table.HasCheckConstraint(
                    "CK_UserBlocks_NotSelf", "\"BlockerUserId\" <> \"BlockedUserId\""));

                block.HasOne<User>()
                    .WithMany()
                    .HasForeignKey(b => b.BlockerUserId)
                    .OnDelete(DeleteBehavior.Restrict);

                block.HasOne<User>()
                    .WithMany()
                    .HasForeignKey(b => b.BlockedUserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}