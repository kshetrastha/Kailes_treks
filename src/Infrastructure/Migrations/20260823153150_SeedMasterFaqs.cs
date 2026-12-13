using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TravelCleanArch.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SeedMasterFaqs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Intentionally empty: new databases start without FAQs.
            // Kept because existing databases have this migration in their history.
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"DELETE FROM ""master_faqs"" WHERE ""Question"" IN ('What is Kailash Mansarovar Trek?', 'How difficult is the trek?', 'What is the best time to visit?', 'Do I need a permit?', 'How long does the trek take?', 'Is altitude sickness common?', 'What is Kailash Parikrama?', 'What should I pack?');");
        }
    }
}
