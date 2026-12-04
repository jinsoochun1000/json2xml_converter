namespace tiki_json2xml_converter.Models;

/// <summary>변환 옵션. Preferences 와 ConvertHistory.OptionsJson 에 JSON 으로 저장된다.</summary>
public class ConvertOptions
{
    // ---- JSON → XML ----

    /// <summary>최상위가 단일 속성 객체가 아닐 때 감쌀 루트 요소명.</summary>
    public string RootElementName { get; set; } = "root";

    /// <summary>XML 선언(&lt;?xml version="1.0" encoding="utf-8"?&gt;) 포함 여부.</summary>
    public bool IncludeXmlDeclaration { get; set; } = true;

    /// <summary>XML 들여쓰기 공백 수. 0 이면 들여쓰기 없음.</summary>
    public int XmlIndentSize { get; set; } = 2;

    /// <summary>배열 요소에 json:Array="true" 속성을 표기할지 여부.</summary>
    public bool WriteArrayAttribute { get; set; }

    // ---- XML → JSON ----

    /// <summary>루트 객체 생략 (omitRootObject).</summary>
    public bool OmitRootObject { get; set; }

    /// <summary>JSON 들여쓰기 여부.</summary>
    public bool JsonIndent { get; set; } = true;

    /// <summary>"true"/"false" → bool, 숫자 문자열 → number 로 값 타입 추론.</summary>
    public bool InferValueTypes { get; set; }

    public ConvertOptions Clone() => (ConvertOptions)MemberwiseClone();

    /// <summary>잘못된 값을 기본값으로 보정한다.</summary>
    public ConvertOptions Normalize()
    {
        if (string.IsNullOrWhiteSpace(RootElementName)) RootElementName = "root";
        RootElementName = RootElementName.Trim();
        if (XmlIndentSize < 0) XmlIndentSize = 0;
        if (XmlIndentSize > 8) XmlIndentSize = 8;
        return this;
    }
}
