param([string]$Root = (Get-Location).Path)
Add-Type -AssemblyName PresentationCore,PresentationFramework,WindowsBase
$fontRoot = Join-Path $Root 'Assets/_Snan/Fonts'
$out = Join-Path $Root 'Assets/_Snan/Resources/PrebakedText'
$localization = Join-Path $Root 'Assets/_Snan/Resources/Localization'
$entries = [Collections.Generic.List[object]]::new()
$chant = [regex]::Match((Get-Content (Join-Path $Root 'Assets/_Snan/Scripts/Ritual/MantraPlayer.cs') -Raw),'DefaultSnanDevanagari = "([^"]+)"').Groups[1].Value
foreach ($lang in 'en','hi','mr') {
    $fontLanguage = if($lang -eq 'mr'){'Marathi'}else{'Hindi'}
    $fontFolder = Join-Path $fontRoot "Tiro_Devanagari_$fontLanguage"
    $fontUri = [Uri]::new(($fontFolder + '/'))
    $font = [Windows.Media.FontFamily]::new($fontUri, "./#Tiro Devanagari $fontLanguage")
    $typeface = [Windows.Media.Typeface]::new($font,[Windows.FontStyles]::Normal,[Windows.FontWeights]::Normal,[Windows.FontStretches]::Normal)
    $culture = [Globalization.CultureInfo]::GetCultureInfo(@{en='en-IN';hi='hi-IN';mr='mr-IN'}[$lang])
    $map = Get-Content (Join-Path $localization "$lang.json") -Raw -Encoding utf8 | ConvertFrom-Json -AsHashtable
    $map['snan.chant']=$chant
    $sections = foreach($i in 1..3){$map["outro.card$i.title"] + "`n" + $map["outro.card$i.body"]}
    $map['snan.history']=$sections -join "`n`n"
    $target = New-Item -ItemType Directory -Path (Join-Path $out $lang) -Force
    foreach ($key in @($map.Keys)) {
        $value = [string]$map[$key]
        if ($value -notmatch '[\u0900-\u097f]' -and $key -ne 'snan.history') { continue }
        $variants = [ordered]@{}
        if($key -eq 'step.dips.instr'){
            foreach($total in 3,5,7){foreach($done in 0..$total){$variants["${key}__${done}_$total"]=$value.Replace('{0}',"$done").Replace('{1}',"$total")}}
        } elseif($key -eq 'outro.dips'){
            foreach($done in 0..7){$variants["${key}__$done"]=$value.Replace('{0}',"$done")}
        } elseif($value.Contains('{0}') -and !$value.Contains('{1}')) {
            foreach($glyph in 'E','F','X','Y','Trigger','A','B','Grip'){$variants["${key}__$glyph"]=$value.Replace('{0}',$glyph)}
        } elseif(!$value.Contains('{0}') -and !$value.Contains('{1}')) {$variants[$key]=$value}
        foreach($entry in $variants.GetEnumerator()){
            $maximum = if ($key -eq 'snan.history') { 1090 } elseif ($key -eq 'snan.chant') { 950 } elseif ($key.StartsWith('snan.')) { 1120 } else { 1400 }
            $form = [Windows.Media.FormattedText]::new($entry.Value,$culture,[Windows.FlowDirection]::LeftToRight,$typeface,48,[Windows.Media.Brushes]::White,1.0)
            $form.MaxTextWidth=$maximum
            $visual=[Windows.Media.DrawingVisual]::new()
            $context=$visual.RenderOpen()
            $context.DrawText($form,[Windows.Point]::new(8,8))
            $context.Close()
            $bitmap=[Windows.Media.Imaging.RenderTargetBitmap]::new([int][Math]::Ceiling($form.Width+16),[int][Math]::Ceiling($form.Height+16),96,96,[Windows.Media.PixelFormats]::Pbgra32)
            $bitmap.Render($visual)
            $png=[Windows.Media.Imaging.PngBitmapEncoder]::new()
            $png.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
            $file=$entry.Key.Replace('.','_')
            $stream=[IO.File]::Create((Join-Path $target.FullName "$file.png"))
            try{$png.Save($stream)}finally{$stream.Dispose()}
            $entries.Add(@{lang=$lang;key=$entry.Key;resourcePath="PrebakedText/$lang/$file"})
        }
    }
}
@{entries=$entries} | ConvertTo-Json -Depth 4 | Set-Content (Join-Path $out 'manifest.json') -Encoding utf8
Write-Output "$($entries.Count) shaped labels"
