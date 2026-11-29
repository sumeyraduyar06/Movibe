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
        }
    }
}