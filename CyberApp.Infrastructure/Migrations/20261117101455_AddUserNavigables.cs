using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CyberApp.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddUserNavigables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_articles_AspNetUsers_ApplicationUserId",
                table: "articles");

            migrationBuilder.DropForeignKey(
                name: "FK_comments_AspNetUsers_ApplicationUserId",
                table: "comments");

            migrationBuilder.DropIndex(
                name: "IX_comments_ApplicationUserId",
                table: "comments");

            migrationBuilder.DropIndex(
                name: "IX_articles_ApplicationUserId",
                table: "articles");

            migrationBuilder.DropColumn(
                name: "ApplicationUserId",
                table: "comments");

            migrationBuilder.DropColumn(
                name: "ApplicationUserId",
                table: "articles");

            migrationBuilder.AlterColumn<string>(
                name: "UserId",
                table: "comments",
                type: "varchar(255)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "longtext")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "AuthorId",
                table: "articles",
                type: "varchar(255)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "longtext")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_comments_UserId",
                table: "comments",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_articles_AuthorId",
                table: "articles",
                column: "AuthorId");

            migrationBuilder.AddForeignKey(
                name: "FK_articles_AspNetUsers_AuthorId",
                table: "articles",
                column: "AuthorId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_comments_AspNetUsers_UserId",
                table: "comments",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_articles_AspNetUsers_AuthorId",
                table: "articles");

            migrationBuilder.DropForeignKey(
                name: "FK_comments_AspNetUsers_UserId",
                table: "comments");

            migrationBuilder.DropIndex(
                name: "IX_comments_UserId",
                table: "comments");

            migrationBuilder.DropIndex(
                name: "IX_articles_AuthorId",
                table: "articles");

            migrationBuilder.AlterColumn<string>(
                name: "UserId",
                table: "comments",
                type: "longtext",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "varchar(255)")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "ApplicationUserId",
                table: "comments",
                type: "varchar(255)",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "AuthorId",
                table: "articles",
                type: "longtext",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "varchar(255)")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "ApplicationUserId",
                table: "articles",
                type: "varchar(255)",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_comments_ApplicationUserId",
                table: "comments",
                column: "ApplicationUserId");

            migrationBuilder.CreateIndex(
                name: "IX_articles_ApplicationUserId",
                table: "articles",
                column: "ApplicationUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_articles_AspNetUsers_ApplicationUserId",
                table: "articles",
                column: "ApplicationUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_comments_AspNetUsers_ApplicationUserId",
                table: "comments",
                column: "ApplicationUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");
        }
    }
}
