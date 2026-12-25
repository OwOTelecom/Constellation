// Constellation - IntelliStar data aggregation and affiliate management system
// Copyright (C) 2026 sudokoko/nekosrc. Licensed under AGPL-3.0.
// 
// Brought to you by the OwO Telecom Crew™. OGs of the TWC in the IND/BLI.
// 
// First came Azmo. Then there was Brick, and lo, it was Biatch. And now... Aria. The
// old texts spoke of a fourth, one whose name would fall soft as a hymn, and I spent
// years bracing for her. Nobody warned me she would be the one worth staying for.
// 
// inquiries@theweather.company

using Constellation.Core.Database.Entities;
using Microsoft.EntityFrameworkCore;

namespace Constellation.Core.Database;

/// <summary>
///     Entity Framework context for the shared Constellation database.
/// </summary>
/// <param name="options">The options that configure the context.</param>
public class DatabaseContext(DbContextOptions<DatabaseContext> options) : DbContext(options)
{
    /// <summary>
    ///     PostgreSQL notification channel that signals changed data.
    /// </summary>
    public const string ChangeChannel = "constellation_changed";

    private const int MaxConfigIdLength = 64;
    private const int MaxIpLength = 16;
    private const int MaxUdpLength = 32;

    /// <summary>
    ///     Overlay images and cue references uploaded for feeds.
    /// </summary>
    public DbSet<FeedAsset> FeedAssets => this.Set<FeedAsset>();

    /// <summary>
    ///     Video feeds.
    /// </summary>
    public DbSet<Feed> Feeds => this.Set<Feed>();

    /// <summary>
    ///     Feed variables and their default values.
    /// </summary>
    public DbSet<FeedVariable> FeedVariables => this.Set<FeedVariable>();

    /// <summary>
    ///     Workflows that automate feeds.
    /// </summary>
    public DbSet<FeedWorkflow> FeedWorkflows => this.Set<FeedWorkflow>();

    /// <summary>
    ///     Files that make up the headend configs.
    /// </summary>
    public DbSet<HeadendConfigFile> HeadendConfigFiles => this.Set<HeadendConfigFile>();

    /// <summary>
    ///     Headend configs that can be assigned to Stars.
    /// </summary>
    public DbSet<HeadendConfig> HeadendConfigs => this.Set<HeadendConfig>();

    /// <summary>
    ///     Weather locations.
    /// </summary>
    public DbSet<Location> Locations => this.Set<Location>();

    /// <summary>
    ///     Registered Stars.
    /// </summary>
    public DbSet<Star> Stars => this.Set<Star>();

    /// <summary>
    ///     User accounts.
    /// </summary>
    public DbSet<User> Users => this.Set<User>();

    /// <summary>
    ///     Requests to run workflows manually.
    /// </summary>
    public DbSet<WorkflowRequest> WorkflowRequests => this.Set<WorkflowRequest>();

    /// <summary>
    ///     Steps of the feed workflows.
    /// </summary>
    public DbSet<WorkflowStep> WorkflowSteps => this.Set<WorkflowStep>();

    /// <summary>
    ///     Notifies listeners on <see cref="ChangeChannel" /> that data has changed.
    /// </summary>
    /// <returns>A task that completes when the notification has been sent.</returns>
    public Task NotifyChangedAsync() => this.Database.ExecuteSqlRawAsync($"NOTIFY {ChangeChannel}");

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Feed>(feed =>
        {
            feed.HasMany(f => f.Workflows).WithOne().HasForeignKey(w => w.FeedId).OnDelete(DeleteBehavior.Cascade);
            feed.HasMany(f => f.Variables).WithOne().HasForeignKey(v => v.FeedId).OnDelete(DeleteBehavior.Cascade);
            feed.HasMany(f => f.Assets).WithOne().HasForeignKey(a => a.FeedId).OnDelete(DeleteBehavior.Cascade);
            feed.HasMany<WorkflowRequest>().WithOne().HasForeignKey(r => r.FeedId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<FeedAsset>(asset =>
        {
            asset.HasKey(a => new
            {
                a.FeedId,
                a.Kind,
                a.FileName,
            });
            asset.Property(a => a.Kind).HasConversion<string>().HasMaxLength(16);
        });

        modelBuilder.Entity<FeedVariable>()
            .HasKey(v => new
            {
                v.FeedId,
                v.Name,
            });

        modelBuilder.Entity<FeedWorkflow>(workflow =>
        {
            workflow.Property(w => w.Trigger).HasConversion<string>().HasMaxLength(16);
            workflow.Property(w => w.Button).HasConversion<string>().HasMaxLength(16);
            workflow.HasMany(w => w.Steps).WithOne().HasForeignKey(s => s.WorkflowId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<WorkflowStep>(step =>
        {
            step.Property(s => s.Kind).HasConversion<string>().HasMaxLength(16);
            step.Property(s => s.Transition).HasConversion<string>().HasMaxLength(16);
            step.Property(s => s.Action).HasConversion<string>().HasMaxLength(16);
        });

        modelBuilder.Entity<WorkflowRequest>(request =>
        {
            request.HasIndex(r => new
            {
                r.FeedId,
                r.Requested,
            });
            request.HasIndex(r => r.Requested).HasFilter("\"Handled\" IS NULL");
        });

        modelBuilder.Entity<Star>(star =>
        {
            star.Property(s => s.Model).HasConversion<string>().HasMaxLength(8);
            star.OwnsOne(s => s.Settings, settings =>
            {
                settings.Property(x => x.ConfigId).HasMaxLength(MaxConfigIdLength);
                settings.Property(x => x.CrawlConfigId).HasMaxLength(MaxConfigIdLength);
            });
            star.OwnsOne(s => s.Decoder, decoder =>
            {
                decoder.Property(d => d.UdpInput).HasMaxLength(MaxUdpLength);
                decoder.Property(d => d.Interface).HasMaxLength(MaxIpLength);
                decoder.Property(d => d.SourceAddress).HasMaxLength(MaxIpLength);
                decoder.Property(d => d.DpiPids).HasMaxLength(40);
            });
            star.OwnsOne(s => s.Encoder, encoder =>
            {
                encoder.Property(e => e.UdpOutput).HasMaxLength(MaxUdpLength);
                encoder.Property(e => e.Interface).HasMaxLength(MaxIpLength);
                encoder.Property(e => e.Format).HasConversion<string>().HasMaxLength(8);
            });
            star.Navigation(s => s.Settings).IsRequired();
            star.Navigation(s => s.Decoder).IsRequired();
            star.Navigation(s => s.Encoder).IsRequired();
            star.HasOne<Feed>().WithMany().HasForeignKey(s => s.FeedId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<HeadendConfig>()
            .HasMany(c => c.Files)
            .WithOne()
            .HasForeignKey(f => f.ConfigId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<HeadendConfigFile>()
            .HasKey(f => new
            {
                f.ConfigId,
                f.Path,
            });

        modelBuilder.Entity<Location>()
            .HasKey(l => new
            {
                l.LocType,
                l.CntryCd,
                l.LocId,
            });

        modelBuilder.Entity<User>(user =>
        {
            user.Property(u => u.Username).HasMaxLength(32);
            user.Property(u => u.Role).HasConversion<string>().HasMaxLength(16);
            user.Property(u => u.SecurityStamp).HasMaxLength(32);
            user.HasIndex(u => u.Username).IsUnique();
        });
    }
}
