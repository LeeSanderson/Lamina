using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Folio.Catalogue.Migrations
{
    /// <inheritdoc />
    public partial class AddBookIsbn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "isbn",
                table: "books",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            // Books added before ISBNs existed get their own ID, so the unique index can be built.
            migrationBuilder.Sql("UPDATE books SET isbn = id::text WHERE isbn = ''");

            migrationBuilder.CreateIndex(
                name: "IX_books_isbn",
                table: "books",
                column: "isbn",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_books_isbn",
                table: "books");

            migrationBuilder.DropColumn(
                name: "isbn",
                table: "books");
        }
    }
}
