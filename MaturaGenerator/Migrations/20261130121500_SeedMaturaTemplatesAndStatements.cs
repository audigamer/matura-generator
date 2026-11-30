using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MaturaGenerator.Migrations
{
    /// <inheritdoc />
    public partial class SeedMaturaTemplatesAndStatements : Migration
    {
        private static string JsonStatements(params string[] statements)
            => JsonSerializer.Serialize(statements);

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            var seedDate = new DateTime(2026, 11, 30, 12, 15, 0, DateTimeKind.Utc);

            // Обновяване на съществуващите задачи (ID 1..3) с няколко условия и spintax
            migrationBuilder.UpdateData(
                table: "ProblemTemplates",
                keyColumn: "Id",
                keyValue: 1,
                column: "Statements",
                value: JsonStatements(
                    "По-големият корен на {уравнението|квадратното уравнение} [@Ax^2 + @Bx + @C = 0] е:",
                    "{Намерете|Определете|Пресметнете} по-големия корен на уравнението [@Ax^2 + @Bx + @C = 0]."
                ));

            migrationBuilder.UpdateData(
                table: "ProblemTemplates",
                keyColumn: "Id",
                keyValue: 2,
                column: "Statements",
                value: JsonStatements(
                    "Коренът на {линейното уравнение|уравнението} [@Ax + @B = @C] е {равен на|} :",
                    "{Намерете|Определете} корена на уравнението [@Ax + @B = @C].",
                    "За коя стойност на x е вярно равенството [@Ax + @B = @C]?"
                ));

            migrationBuilder.UpdateData(
                table: "ProblemTemplates",
                keyColumn: "Id",
                keyValue: 3,
                column: "Statements",
                value: JsonStatements(
                    "{Решете|Намерете корена на} уравнението [@Ax - @B = @C]. Стойността на x е:",
                    "{Намерете|Пресметнете} неизвестното x от уравнението [@Ax - @B = @C]."
                ));

            // Нови задачи за НВО 7. клас (ID 4..11)
            migrationBuilder.InsertData(
                table: "ProblemTemplates",
                columns: new[] { "Id", "Title", "Statements", "TargetGrade", "CreatedAt" },
                values: new object[,]
                {
                    {
                        4,
                        "Събиране на обикновени дроби",
                        JsonStatements(
                            "{Пресметнете|Намерете|Изчислете} стойността на {числовия израз|израза} [@A/@B + @C/@D].",
                            "На колко е {равен|равна стойността на} сборът [@A/@B + @C/@D]?",
                            "Сборът на дробите [@A/@B] и [@C/@D] е равен на:"
                        ),
                        7,
                        seedDate
                    },
                    {
                        5,
                        "Числов израз с обикновени дроби",
                        JsonStatements(
                            "{Пресметнете|Намерете|Изчислете} стойността на израза [(@A/@B + @C/@D) * @E].",
                            "На колко е {равен|равно} произведението [(@A/@B + @C/@D) * @E]?"
                        ),
                        7,
                        seedDate
                    },
                    {
                        6,
                        "Линейно уравнение с дроби",
                        JsonStatements(
                            "{Решете|Намерете корена на} уравнението [(x + @A)/@B - (x - @C)/@D = @E]. Стойността на x е:",
                            "Коренът на {уравнението|линейното уравнение} [(x + @A)/@B - (x - @C)/@D = @E] е:"
                        ),
                        7,
                        seedDate
                    },
                    {
                        7,
                        "Проценти (намаление на цена)",
                        JsonStatements(
                            "Цена на {стока|артикул} е [@A] лева. След намаление с [@B] процента, каква е {новата|крайната} цена в лева?",
                            "{Стока|Артикул} струва [@A] лева. Ако цената {се намали|бъде намалена} с [@B] процента, колко лева ще струва?"
                        ),
                        7,
                        seedDate
                    },
                    {
                        8,
                        "Формули за съкратено умножение",
                        JsonStatements(
                            "{Намерете|Пресметнете|Изчислете} числената стойност на израза [(@Ax + @B)^2 - (@Ax - @B)^2] при [x = @C].",
                            "Стойността на израза [(@Ax + @B)^2 - (@Ax - @B)^2] за [x = @C] е равна на:"
                        ),
                        7,
                        seedDate
                    },
                    {
                        9,
                        "Най-голямо цяло решение на неравенство",
                        JsonStatements(
                            "{Намерете|Определете} най-голямото цяло число, което е решение на {неравенството|линейното неравенство} [@Ax - @B < @C].",
                            "Кое е най-голямото цяло решение на неравенството [@Ax - @B < @C]?"
                        ),
                        7,
                        seedDate
                    },
                    {
                        10,
                        "Съседни ъгли в дадено отношение",
                        JsonStatements(
                            "Два съседни ъгъла се отнасят както [@A : @B]. {Намерете|Пресметнете|Определете} големината на по-малкия ъгъл в градуси.",
                            "Отношението на два съседни ъгъла е [@A : @B]. Колко градуса е {по-малкият|по-малкият от тях}?"
                        ),
                        7,
                        seedDate
                    },
                    {
                        11,
                        "Текстова задача за движение (среща)",
                        JsonStatements(
                            "Разстоянието между два града е [@A] километра. От двата града едновременно един срещу друг тръгват два {автомобила|камиона} със скорости [@B] км/ч и [@C] км/ч. След колко часа ще се срещнат?",
                            "Два {автомобила|влака} тръгват едновременно един срещу друг от два града на разстояние [@A] км със скорости [@B] км/ч и [@C] км/ч. След колко часа ще се {срещнат|засекат}?"
                        ),
                        7,
                        seedDate
                    }
                });

            migrationBuilder.InsertData(
                table: "DomainConstraints",
                columns: new[] { "Id", "ProblemTemplateId", "ConstantNames", "Discriminator", "MinValue", "MaxValue" },
                values: new object[,]
                {
                    // Template 4
                    { 10, 4, "A", "IntDomain", 1, 9 },
                    { 11, 4, "B", "IntDomain", 2, 8 },
                    { 12, 4, "C", "IntDomain", 1, 9 },
                    { 13, 4, "D", "IntDomain", 2, 8 },
                    // Template 5
                    { 14, 5, "A", "IntDomain", 1, 7 },
                    { 15, 5, "B", "IntDomain", 2, 6 },
                    { 16, 5, "C", "IntDomain", 1, 7 },
                    { 17, 5, "D", "IntDomain", 2, 6 },
                    { 18, 5, "E", "IntDomain", 2, 12 },
                    // Template 6
                    { 19, 6, "A", "IntDomain", 1, 8 },
                    { 20, 6, "B", "IntDomain", 2, 5 },
                    { 21, 6, "C", "IntDomain", 1, 8 },
                    { 22, 6, "D", "IntDomain", 2, 5 },
                    { 23, 6, "E", "IntDomain", 1, 6 },
                    // Template 7
                    { 24, 7, "A", "IntDomain", 40, 200 },
                    { 25, 7, "B", "IntDomain", 10, 45 },
                    // Template 8
                    { 26, 8, "A", "IntDomain", 1, 3 },
                    { 27, 8, "B", "IntDomain", 1, 3 },
                    { 28, 8, "C", "IntDomain", -3, 4 },
                    // Template 9
                    { 29, 9, "A", "IntDomain", 2, 6 },
                    { 30, 9, "B", "IntDomain", 1, 12 },
                    { 31, 9, "C", "IntDomain", 5, 30 },
                    // Template 10
                    { 32, 10, "A", "IntDomain", 3, 7 },
                    { 33, 10, "B", "IntDomain", 4, 11 },
                    // Template 11
                    { 34, 11, "A", "IntDomain", 120, 480 },
                    { 35, 11, "B", "IntDomain", 40, 80 },
                    { 36, 11, "C", "IntDomain", 40, 80 }
                });

            migrationBuilder.InsertData(
                table: "TemplateRules",
                columns: new[] { "Id", "ProblemTemplateId", "Expression" },
                values: new object[,]
                {
                    // Template 4
                    { 8, 4, "A % B != 0" },
                    { 9, 4, "C % D != 0" },
                    { 10, 4, "B != D" },
                    { 11, 4, "A != C" },
                    { 12, 4, "C * 4 != D" },
                    { 13, 4, "isinteger(10 * (A * 1.0 / B + C * 1.0 / D))" },
                    { 14, 4, "Abs((A * 1.0 / D + C * 1.0 / B) - (A * 1.0 / B + C * 1.0 / D) - 1) > 0.01" },
                    // Template 5
                    { 15, 5, "A % B != 0" },
                    { 16, 5, "C % D != 0" },
                    { 17, 5, "B != D" },
                    { 18, 5, "isinteger((A * 1.0 / B + C * 1.0 / D) * E)" },
                    { 19, 5, "(A * 1.0 / B + C * 1.0 / D) * E <= 30" },
                    // Template 6
                    { 20, 6, "B != D" },
                    { 21, 6, "A * D != B * C" },
                    { 22, 6, "isinteger((E * B * D - A * D - B * C) * 1.0 / (D - B))" },
                    // Template 7
                    { 23, 7, "A % 10 == 0" },
                    { 24, 7, "B % 5 == 0" },
                    { 25, 7, "A != 100" },
                    { 26, 7, "isinteger(A * (100 - B) / 100.0)" },
                    { 27, 7, "A * B / 100.0 != A - B" },
                    // Template 8
                    { 28, 8, "C != 0" },
                    // Template 9
                    { 29, 9, "isinteger((C + B) / A)" },
                    // Template 10
                    { 30, 10, "A < B" },
                    { 31, 10, "180 % (A + B) == 0" },
                    // Template 11
                    { 32, 11, "A % 20 == 0" },
                    { 33, 11, "B % 10 == 0" },
                    { 34, 11, "C % 10 == 0" },
                    { 35, 11, "B != C" },
                    { 36, 11, "A % (B + C) == 0" }
                });

            migrationBuilder.InsertData(
                table: "AnswerRules",
                columns: new[] { "Id", "ProblemTemplateId", "CorrectAnswerRule", "Discriminator", "SliderBottomBound", "SliderUpperBound", "ChoiceRules" },
                values: new object[,]
                {
                    {
                        4,
                        4,
                        "(A * 1.0 / B) + (C * 1.0 / D)",
                        "MultiChoiceAnswerRule",
                        null,
                        null,
                        "[\"(A * 1.0 / B) - (C * 1.0 / D)\",\"(A * 1.0 / D) + (C * 1.0 / B)\",\"(A * 1.0 / B) + (C * 1.0 / D) + 1\"]"
                    },
                    {
                        5,
                        5,
                        "(A * 1.0 / B + C * 1.0 / D) * E",
                        "CustomAnswerRule",
                        1,
                        30,
                        null
                    },
                    {
                        6,
                        6,
                        "(E * B * D - A * D - B * C) * 1.0 / (D - B)",
                        "MultiChoiceAnswerRule",
                        null,
                        null,
                        "[\"(E * B * D + A * D - B * C) * 1.0 / (D - B)\",\"(E * B * D - A * D + B * C) * 1.0 / (D - B)\",\"(E * B * D + A * D + B * C) * 1.0 / (D - B)\"]"
                    },
                    {
                        7,
                        7,
                        "A * (100 - B) / 100.0",
                        "MultiChoiceAnswerRule",
                        null,
                        null,
                        "[\"A * (100 + B) / 100.0\",\"A * B / 100.0\",\"A - B\"]"
                    },
                    {
                        8,
                        8,
                        "4 * A * B * C",
                        "CustomAnswerRule",
                        -110,
                        150,
                        null
                    },
                    {
                        9,
                        9,
                        "(C + B) / A - 1",
                        "CustomAnswerRule",
                        0,
                        25,
                        null
                    },
                    {
                        10,
                        10,
                        "A * 180 / (A + B)",
                        "MultiChoiceAnswerRule",
                        null,
                        null,
                        "[\"B * 180 / (A + B)\",\"A * 90 / (A + B)\",\"180 / (A + B)\"]"
                    },
                    {
                        11,
                        11,
                        "A / (B + C)",
                        "CustomAnswerRule",
                        1,
                        6,
                        null
                    }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "AnswerRules",
                keyColumn: "Id",
                keyValues: new object[] { 4, 5, 6, 7, 8, 9, 10, 11 });

            migrationBuilder.DeleteData(
                table: "TemplateRules",
                keyColumn: "Id",
                keyValues: new object[]
                {
                    8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22,
                    23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35, 36
                });

            migrationBuilder.DeleteData(
                table: "DomainConstraints",
                keyColumn: "Id",
                keyValues: new object[]
                {
                    10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23,
                    24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35, 36
                });

            migrationBuilder.DeleteData(
                table: "ProblemTemplates",
                keyColumn: "Id",
                keyValues: new object[] { 4, 5, 6, 7, 8, 9, 10, 11 });

            migrationBuilder.UpdateData(
                table: "ProblemTemplates",
                keyColumn: "Id",
                keyValue: 1,
                column: "Statements",
                value: "[\"По-големият корен на уравнението [@Ax^2 + @Bx + @C = 0] е:\"]");

            migrationBuilder.UpdateData(
                table: "ProblemTemplates",
                keyColumn: "Id",
                keyValue: 2,
                column: "Statements",
                value: "[\"Коренът на линейното уравнение [@Ax + @B = @C] е равен на:\"]");

            migrationBuilder.UpdateData(
                table: "ProblemTemplates",
                keyColumn: "Id",
                keyValue: 3,
                column: "Statements",
                value: "[\"Решете уравнението [@Ax - @B = @C]. Стойността на x е:\"]");
        }
    }
}
