namespace TikiConverter.Services;

/// <summary>에디터 툴바의 "샘플 삽입" 데이터.</summary>
public static class SampleData
{
    public const string Json = """
        {
          "order": {
            "@id": "ORD-2026-0001",
            "@status": "paid",
            "customer": {
              "name": "홍길동",
              "email": "hong@example.com",
              "vip": true
            },
            "items": [
              { "sku": "BK-001", "title": "자료구조 입문", "qty": 1, "price": 18000 },
              { "sku": "BK-002", "title": "알고리즘 연습", "qty": 2, "price": 22000.50 }
            ],
            "memo": { "#text": "문 앞에 놓아주세요" },
            "orderedAt": "2026-12-03T10:15:00+09:00"
          }
        }
        """;

    public const string Xml = """
        <?xml version="1.0" encoding="utf-8"?>
        <catalog version="2.1" xmlns:x="urn:tiki:ext">
          <!-- 도서 목록 샘플 -->
          <book id="BK-001" lang="ko">
            <title>자료구조 입문</title>
            <author>김철수</author>
            <price currency="KRW">18000</price>
            <tags>
              <tag>CS</tag>
              <tag>기초</tag>
            </tags>
          </book>
          <book id="BK-002" lang="en">
            <title>Algorithms &amp; Practice</title>
            <author>Jane Doe</author>
            <price currency="USD">29.99</price>
            <summary><![CDATA[<b>Bold</b> 설명은 CDATA 로 보존됩니다.]]></summary>
            <x:note>네임스페이스 접두어 예시</x:note>
          </book>
        </catalog>
        """;
}
