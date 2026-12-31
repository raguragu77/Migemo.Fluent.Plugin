# 辞書の出典とライセンス

`dictionary.txt` は、次の素材から読みと語の組を抽出して作成した辞書です（`build-dict.ps1` と `Migemo.DictBuilder`）。読みはひらがな、または小文字の英字に統一し、重複を除いています。

| 素材 | 抽出した内容 | ライセンス |
|---|---|---|
| [UniDic 2.1.2](https://clrd.ninjal.ac.jp/unidic_archive/cwj/2.1.2/unidic-mecab-2.1.2_src.zip)（The UniDic Consortium） | 漢字を含む語とその読み（単語コスト 8,500 以下）、英単語とカタカナの組 | GPL、LGPL、BSD から BSD を選択（`LICENSE-UniDic.txt`） |
| [Mozc](https://github.com/google/mozc/tree/83e3c2bc7dd937cdfaeefc12dffce68a1e4a58bb/src/data) | 漢字を含む語とその読み（単語コスト 6,500 以下）、単漢字の読み | BSD ほか、NAIST と ICOT の条項を含む（`LICENSE-Mozc.txt`） |
| [SudachiDict](https://github.com/WorksApplications/SudachiDict/blob/830bf9e1313f6f75235ba87ee041e144dbcad8c1/src/main/text/synonyms.txt) の同義語辞書（Copyright (c) 2017-2023 Works Applications Co., Ltd.） | 英単語とカタカナの組 | Apache License 2.0（`LICENSE-SudachiDict.txt`） |
