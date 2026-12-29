namespace DrUalcman.SampleDatabase.Generator.Data.Generators;

/// <summary>What the customers write in their reviews and surveys, in Spanish, by how happy they are (1 to 5).</summary>
public static class ReviewTexts
{
    private static readonly string[][] TitlesByRating =
    [
        ["Muy decepcionado", "No lo recomiendo", "Se rompió enseguida"],
        ["Esperaba más", "Calidad justa", "No es lo que parecía"],
        ["Correcto", "Cumple sin más", "Está bien por el precio"],
        ["Buena compra", "Muy contento", "Buen producto"],
        ["Excelente", "Perfecto para competir", "El mejor que he tenido", "Lo volvería a comprar"]
    ];

    private static readonly string[][] BodiesByRating =
    [
        ["Las costuras se abrieron a las dos semanas de entrenar.", "El tejido se encogió mucho en el primer lavado.", "Llegó con un defecto y tuve que pedir la devolución."],
        ["La talla grande me queda corta de mangas.", "El color destiñe un poco al lavarlo.", "Es más fino de lo que esperaba para el precio."],
        ["Hace su función en los entrenamientos del club.", "La talla es la de siempre, aunque el tejido es algo rígido al principio.", "Llegó en el plazo previsto, sin más."],
        ["Buena relación calidad precio, lo uso tres días por semana.", "La talla grande me queda perfecta y el cuello es firme.", "Mi hijo está encantado y aguanta bien los lavados."],
        ["Aguanta los agarres en randori sin deformarse.", "Lo uso para competir y el tejido es resistente pero cómodo.", "Envío rapidísimo y la talla grande es exacta.", "Calidad excelente, se nota en el cuello y las rodillas."]
    ];

    private static readonly string[] SurveyRemarks =
    [
        "Todo perfecto, gracias.", "El paquete llegó un día tarde.", "Me gustaría poder elegir la hora de entrega.", "Muy buena atención.",
        "La caja llegó algo dañada, pero el producto bien.", "Repetiré."
    ];

    public static string TitleFor(int rating, SampleRandom random) => random.Pick(TitlesByRating[rating - 1]);

    public static string BodyFor(int rating, SampleRandom random) => random.Pick(BodiesByRating[rating - 1]);

    public static string SurveyRemark(SampleRandom random) => random.Pick(SurveyRemarks);
}
