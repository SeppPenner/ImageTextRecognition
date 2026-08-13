// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ImageOcrReader.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   The image OCR reader class.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace ImageTextRecognition;

/// <inheritdoc cref="IImageOcrReader"/>
/// <summary>
/// The image OCR reader class.
/// </summary>
/// <seealso cref="IImageOcrReader"/>
public class ImageOcrReader : IImageOcrReader
{
    /// <inheritdoc cref="IImageOcrReader"/>
    /// <summary>
    /// Reads the text on the given image.
    /// </summary>
    /// <param name="fileName">The file name.</param>
    /// <param name="languageIdentifier">The identifier of the language to read, e.g. de-DE.</param>
    /// <returns>The read <see cref="string"/>.</returns>
    /// <seealso cref="IImageOcrReader"/>
    public string ReadTextOnImage(string fileName, string languageIdentifier)
    {
        var ocrHelper = new IronTesseract
        {
            Language = GetOcrLanguage(languageIdentifier)
        };

        using var input = new OcrInput(fileName);
        input.Deskew();
        input.DeNoise();
        var result = ocrHelper.Read(input);
        return result.Text;
    }

    /// <summary>
    /// Gets the OCR language for the given language identifier.
    /// </summary>
    /// <param name="languageIdentifier">The identifier of the language to read, e.g. de-DE.</param>
    /// <returns>The <see cref="OcrLanguage"/> to read the image with.</returns>
    private static OcrLanguage GetOcrLanguage(string languageIdentifier)
    {
        // Only the German data is shipped as an extra file, everything else falls back to the
        // English data that is built into IronOCR itself.
        return languageIdentifier switch
        {
            "de-DE" => OcrLanguage.German,
            _ => OcrLanguage.English
        };
    }
}
