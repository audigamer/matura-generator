using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MaturaGenerator.Migrations
{
    /// <inheritdoc />
    public partial class AddAlternativeStatementsToProblemTemplate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Statements",
                table: "ProblemTemplates",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.Sql(
                "UPDATE ProblemTemplates SET Statements = '[\"' + STRING_ESCAPE(Statement, 'json') + '\"]' WHERE Statement IS NOT NULL;");

            migrationBuilder.DropColumn(
                name: "Statement",
                table: "ProblemTemplates");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Statement",
                table: "ProblemTemplates",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql(
                "UPDATE ProblemTemplates SET Statement = ISNULL(JSON_VALUE(Statements, '$[0]'), '');");

            migrationBuilder.DropColumn(
                name: "Statements",
                table: "ProblemTemplates");
        }
    }
}
