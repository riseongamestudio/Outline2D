# OutlineRenderer

[← RiseOn.Outline2D](../../../README.md)

`OutlineRenderer` viền một nhóm `Renderer`, hợp đồng là `IOutlineRenderer`: sprite, hay mesh như
`MeshRenderer` của skeleton Spine, chung một silhouette. Viền, cùng bóng đổ
tùy chọn ([Lớp nền](../../README.md#bóng-đổ)), được vẽ bằng một `SpriteRenderer` tự sinh trên con
ẩn ([Lớp nền](../../README.md#con-ẩn-vẽ-viền)); màu, bóng, sorting và mask interaction đặt trên
component. Thư mục này còn chứa shader viền và nguồn vẽ `RendererSource`; phần chụp và distance
field dùng chung với `OutlineGraphic` ([Field](../../Field/README.md)).

- [Hợp đồng của SetTargets](#hợp-đồng-của-settargets)
- [Hệ tọa độ và thời điểm chụp](#hệ-tọa-độ-và-thời-điểm-chụp)
- [Vẽ bằng SpriteRenderer](#vẽ-bằng-spriterenderer)
- [Setting](#setting)
- [Chọn Resolution](#chọn-resolution)
- [Độ dày và bóng theo zoom](#độ-dày-và-bóng-theo-zoom)
- [Nguồn vẽ](#nguồn-vẽ)
- [Shader](#shader)
- [Giới hạn](#giới-hạn)

## Hợp đồng của SetTargets

- Chuỗi renderer được đọc hết ngay trong lúc gọi rồi bỏ; renderer null bị bỏ qua. Truyền `null`
  hoặc chuỗi rỗng là tắt viền.
- Viền cũ tắt ngay lúc gọi, vì nó thuộc về nhóm cũ. Viền mới hiện ngay trong frame đó với độ trễ
  `Immediate`, sau vài frame với `Async` (xem [Hiệu năng](../../Performance/README.md)).
- Gọi nhiều lần trong một frame thì chỉ lần cuối được chụp. Kết quả của một lần chụp về
  sau khi đã có lần gọi mới thì bị bỏ.
- Với tần suất `OnDemand`, silhouette chụp một lần: nhóm đổi hình dạng giữa chừng (bật, tắt, đổi
  sprite) thì phải gọi lại `SetTargets`. Nhóm tự đổi hình dạng (skeleton, sprite có animation) thì
  dùng `FrameInterval` hoặc `TimeInterval` để chụp lại định kỳ. Renderer bị tắt, nằm trên
  GameObject inactive hay có sprite rỗng lúc chụp thì không có trong silhouette lần đó.

Với `FrameInterval` hoặc `TimeInterval`, người gọi không cần đổi danh sách khi mọi target
bị tắt, hủy hoặc không còn drawable: viền cũ ẩn ngay khi lần chụp đến hạn xác nhận nhóm
rỗng. Capture vẫn thử lại theo interval, và viền phục hồi khi target vẽ được trở lại.
Với `OnDemand`, người gọi dùng lại `SetTargets` để yêu cầu capture mới.

## Hệ tọa độ và thời điểm chụp

Silhouette được chụp trong không gian local của `OutlineRenderer`, không phải của camera. Vì vậy
nhóm di chuyển, camera di chuyển hay zoom đều không cần chụp lại, với điều kiện nhóm cứng so
với `OutlineRenderer` từ lúc chụp tới lần gọi sau: làm nó thành con của nhóm, hoặc cho nó bám
nhóm bằng Position / Rotation / Scale Constraint.

Chụp chạy trong `LateUpdate` của frame gọi, không chạy ngay trong `SetTargets`. Trong
`PreLateUpdate` của Unity, `ConstraintManagerUpdate` đứng trước `ScriptRunBehaviourLateUpdate`
(đã đo trên Unity 6000.3), nên lúc chụp thì constraint vừa đổi nguồn đã kịp đặt `OutlineRenderer`
vào đúng nhóm mới. Nếu bám bằng script tự viết trong `LateUpdate` thì thứ tự giữa hai script
không được bảo đảm; khi đó hãy cập nhật vị trí trong `Update`.

## Vẽ bằng SpriteRenderer

- Sprite của viền phủ phần field của khung chụp: một pixel của sprite là một texel, pivot đặt
  đúng gốc tọa độ của transform, nên không gian local của sprite trùng với của `OutlineRenderer`.
  Pivot và pixels per unit chỉ đặt được lúc tạo sprite, nên lần chụp có khung mới (gốc, cỡ texel
  hay số texel khác đi) tạo sprite mới và hủy sprite cũ; lần chụp có đúng khung cũ, như nhóm đứng
  yên được chụp lại định kỳ, dùng lại sprite cũ vì chỉ nội dung texture đổi.
- Rect của sprite chạy từ tâm texel đầu tới tâm texel cuối của khung, nên bốn góc nằm đúng tâm
  texel và lọc tuyến tính không với ra ngoài khung chụp. `Sprite.Create` giữ nguyên rect lẻ nửa
  texel (đã đo) và tốn vài µs; đặt góc bằng `Sprite.OverrideGeometry` thì tốn khoảng 190 µs mỗi
  lần chụp (đo trong Editor), nên không dùng.
- *Sorting Layer*, *Order* và SortingGroup phía trên có tác dụng như với mọi sprite.
- *Mask Interaction* được giao cho `SpriteRenderer` của con, và SpriteMask cắt viền như cắt một
  sprite. Đã đo với shader viền: không có mask thì *Visible Inside Mask* không vẽ gì; mask phủ
  nửa trái thì phần trong mask cộng phần ngoài mask đúng bằng cả viền.
- `SpriteRenderer` của con được sinh mới nên luôn ở *Draw Mode* Simple và không lật; không ai
  khác chạm tới nó.
- Đã đo trong Editor: đỉnh và UV của sprite trùng với quad tính từ khung chụp (lệch cỡ 1e-7);
  màu viền đổi theo `Color`; nhóm phóng to gấp đôi thì viền vẫn dày đúng bằng số pixel cũ, tức
  là không batching nào làm mất scale của object mà shader cần.

## Setting

Người chỉnh viền dùng Inspector hoặc property trên `IOutlineRenderer`; XML doc và
comment cạnh field mô tả API. Xem [Lớp nền](../../README.md#chỉnh-setting-trong-play-mode)
để biết thay đổi nào cần chụp lại và [Độ dày và bóng theo zoom](#độ-dày-và-bóng-theo-zoom)
để chọn range. Mục *Shadow* vẫn mở và sửa được khi bóng tắt; các field phụ thuộc kiểu
bóng thụt dưới *Type*.

Người chọn ngân sách cần tính cả vùng đệm: range độ dày hoặc tầm với bóng càng lớn thì
cùng `Resolution` mỗi texel phủ nhiều world hơn. Bộ đệm giữ sẵn theo cạnh lớn nhất,
nên nhóm rất dẹt không tận dụng hết ngân sách (xem [Field](../../Field/README.md#khung-chụp-theo-ngân-sách-texel)).
Ở `Resolution` 256, không bóng dùng khoảng 768 KB GPU và 2.1 MB CPU;
bóng `Directional` dùng khoảng 2.3 MB GPU và 5.8 MB CPU. `Fast` cần thêm
4.5 MB GPU khi không có bóng `Directional`, 6 MB khi có bóng. Đây là chi phí bộ đệm,
không phải số đo thời gian render.

Người gán sorting cần lưu ý: ID layer không còn hợp lệ được renderer đưa về Default;
`SortingOrder` ngoài miền 16 bit bị cuộn như `Renderer.sortingOrder`, còn Inspector kẹp
trong miền hợp lệ. Màu và alpha của target không đổi silhouette vì capture chỉ đọc
alpha texture.

## Chọn Resolution

Người chọn độ phân giải có thể tham khảo phép đo nhóm sprite 3.5 × 3 world, vùng đệm 0.2, render 1080 × 1920.
Lệch mép là độ dịch trung bình của mép viền so với bản 1024, tính bằng pixel màn hình;
distance transform và upload đo trong Editor (Ryzen 9, Burst).

| `Resolution` | Texel (world) | Lệch mép, ortho 5.5 | Lệch mép, ortho 25 | Distance transform, 1 luồng / 2 worker | Upload |
|---|---|---|---|---|---|
| 64 | 0.060 | 2.2 px | 0.6 px | 0.07 / 0.06 ms | < 0.01 ms |
| 128 | 0.029 | 1.1 px | 0.4 px | 0.27 / 0.14 ms | 0.02 ms |
| 256 | 0.014 | 0.5 px | 0.1 px | 0.95 / 0.59 ms | 0.04 ms |
| 512 | 0.0071 | 0.3 px | 0.05 px | 3.8 / 2.2 ms | 0.13 ms |
| 1024 | 0.0036 | mốc | mốc | 16.4 / 8.5 ms | 0.74 ms |

- Lệch mép giảm một nửa mỗi lần `Resolution` gấp đôi, và bằng khoảng 1/5 kích thước một texel
  trên màn hình. Trong ảnh so sánh, lệch cỡ nửa pixel trở xuống thì mép viền trông mịn; từ 1 px
  trở lên thì thấy gợn sóng dọc các cạnh chéo (128 và 64 ở zoom gần).
- Texel tỉ lệ với cỡ nhóm: nhóm to gấp đôi thì cần `Resolution` gấp đôi để giữ cùng độ mịn.
- Vùng đệm cũng ăn vào ngân sách: bóng xa và mềm làm khung rộng ra, mỗi texel phủ nhiều world hơn,
  nên có thể cần nâng `Resolution` để giữ mép viền mịn như khi không có bóng.
- Chi phí tăng theo `Resolution²`. Trên OPPO CPH2121, distance transform một luồng đo được
  3.1 ms ở 256 và 12.6 ms ở 512, khoảng 3.3 lần số Editor ở trên (bảng đầy đủ ở
  [Field](../../Field/README.md#đo-trên-máy-thật)).

## Độ dày và bóng theo zoom

`widthRange.x` là độ dày (đơn vị world) khi camera có orthographic size bằng
`orthoRange.x`, `widthRange.y` ứng với `orthoRange.y`. Ở giữa thì nội suy tuyến tính, ra ngoài
khoảng thì giữ ở đầu gần nhất. Hai đầu cùng tỉ lệ với nhau là độ dày không đổi theo pixel màn
hình; hai đầu bằng nhau là độ dày không đổi theo world.

`shadowDistanceRange` và `shadowSoftnessRange` theo đúng cách đó, cùng một `orthoRange`, nên
vành và bóng giữ nguyên tỉ lệ với nhau ở mọi mức zoom. Khoảng cách chỉ là chỗ shader đọc field,
nên đổi liên tục; độ mềm ở mức zoom đang vẽ cũng vào shader để chọn giữa mép sắc từ khoảng cách
và blur (xem [Lớp nền](../../README.md#bóng-đổ)). Phần blur thì đã nướng: mỗi lần chụp làm ba
mức, mỗi mức là một mức zoom (hai đầu của `orthoRange` và một mức ở giữa), nở theo độ dày và blur
theo độ mềm của chính mức zoom đó; shader pha hai mức kề nhau theo zoom đang vẽ.

Shader pha vị trí mép chứ không pha độ phủ. Hai mức nở theo hai độ dày khác nhau có mép lệch
nhau; pha độ phủ thì thấy cả hai mép, thành một dốc lúc rộng lúc hẹp khi zoom. Mép đã blur gần
với đường cong logistic, nên logit của độ phủ là khoảng cách tới mép chia cho độ rộng blur; shader
pha các logit (nhân độ rộng blur của từng mức, tính cả phần mềm do nửa độ phân giải) rồi đổi
ngược ra độ phủ. Trên mép thẳng, kết quả gần như một lần blur ở độ dày và độ mềm nằm giữa hai
mức (mép blur là đường Gauss, chỉ gần logistic); ở góc và chỗ mảnh thì sai khác lớn hơn, nhưng ở
đâu kết quả cũng nằm giữa độ phủ của hai mức.

Mức giữa đặt ở chỗ độ mềm bằng trung bình nhân của hai đầu (đầu sắc hơn được nâng lên ít nhất
1/16 đầu mềm hơn trước khi lấy trung bình nhân, nên một đầu bằng 0 vẫn có mức ở giữa; hai đầu
bằng nhau thì mức giữa ở chính giữa). Với dải độ mềm tới 4:1, hai mức kề nhau cách nhau không quá
2 lần, nên ở góc và chỗ mảnh hai mức vẫn gần nhau.

Camera chỉ tham gia lúc vẽ: shader đọc ortho size của chính camera đang vẽ nên nhiều camera vẫn
đúng, và zoom không bao giờ phải chụp lại. Khâu chụp chỉ cần một hằng số làm vùng đệm quanh
silhouette: độ dày lớn nhất, `max(widthRange)`, cộng tầm với lớn nhất của bóng khi có bóng
(`max(shadowDistanceRange) + max(shadowSoftnessRange)` với `Directional`, `max(shadowSpreadRange)`
với `Spread`). Vì vậy range rộng thì vùng đệm to và mỗi texel phủ nhiều world hơn: đó là cái giá của
việc cho độ dày và bóng chạy theo zoom.

Độ dày theo world được đổi sang không gian local bằng scale hiện tại của `OutlineRenderer`, nên
nhóm nảy (scale) sau lúc chụp thì viền vẫn giữ đúng độ dày world. Viền bị kẹp để không vượt
vùng đệm đã chụp. Khoảng cách và mép sắc của bóng cũng được tính lại như vậy; phần blur thì đã
nướng theo scale lúc chụp nên co giãn theo nhóm.

## Nguồn vẽ

`RendererSource` vẽ mỗi renderer bằng `DrawRenderer` vào mask, với hình học hiện tại của chính
renderer đó. Với sprite, Unity đưa vào texture của sprite và hình học đã lật sẵn theo `flipX` /
`flipY` (đã đo: trùng khít với việc tự dựng mesh từ `sprite.vertices`, cả khi lật), nên shader mask
không xử lý lật. Renderer khác vẽ từng submesh, mỗi submesh với texture chính (`mainTexture`) của
material ở submesh đó; submesh mà material không có texture chính thì bị bỏ qua (xem
[Shader](../../Shaders/README.md#shader-mask-chỉ-đọc-alpha-của-texture)). Bounds của nhóm lấy từ
`localBounds` của từng renderer.

## Shader

`OutlineRenderer.shader` (`RiseOn/Outline2D/OutlineRenderer`), viết cho URP (tag
`UniversalPipeline`), là material của `SpriteRenderer` trên con ẩn. Người kiểm mép trong
cần dùng mốc `d = 1`, khác mốc `d = 0.5` của Graphic
([Lớp nền](../../README.md#vành-viền)); các điểm tích hợp cần lưu ý:

- Field là texture của sprite, `SpriteRenderer` đưa vào `_MainTex`. Kích thước field nằm trong
  `_FieldSize` trên material riêng của component, không trông vào `_MainTex_TexelSize`.
- Màu: `SpriteRenderer.color` tới shader qua `unity_SpriteColor` và màu đỉnh, shader nhân cả
  hai như shader sprite của URP (`Sprite-Unlit-Default`). Blend thường, alpha không nhân trước,
  như mọi shader sprite.
- Shader không khai báo stencil: stencil của SpriteMask do `SpriteRenderer` đặt theo *Mask
  Interaction*, như với shader sprite của URP.
- *Flip X* / *Flip Y* không được áp: quad đã nằm đúng không gian của object, lật nó sẽ đẩy viền
  lệch khỏi nhóm.
- Độ dày tính ngay trong vertex shader: đọc `unity_OrthoParams.y` (ortho size của camera đang
  vẽ), nội suy độ dày world theo `_OrthoRange` / `_WidthRange`, đổi sang texel bằng độ dài trục
  X của ma trận object và `_TexelSize`, rồi kẹp ở `_MaxRadius` để vành không chạy ra khỏi vùng
  đã chụp. Không script nào phải cập nhật material theo camera.
- Bóng cũng tính trong vertex shader với cùng hệ số zoom: khoảng cách nội suy từ
  `_ShadowDistanceRange`, nhân hướng `_ShadowDirection` (trục world), đổi sang không gian object
  bằng ma trận world-to-object rồi sang texel; hệ số zoom đổi thành trọng số của hai mức kề nhau (G
  là đầu gần, B là mức giữa ở `_ShadowLevels.x`, A là đầu xa), nhân độ rộng blur của từng mức để
  fragment pha theo logit (xem [Độ dày và bóng theo zoom](#độ-dày-và-bóng-theo-zoom)). Độ mềm nội
  suy từ `_ShadowSoftnessRange`, đổi sang texel như độ dày, thành độ rộng ramp của mép sắc và tỉ lệ
  pha giữa mép sắc và blur. Fragment đọc R, G, B, A tại điểm đã dịch, bỏ những điểm nằm ngoài khung
  (`_FrameSize`), rồi vẽ vành đè lên bóng.
- `_ShadowLevels.w` cho biết field đang hiện có các mức bóng hay không. Field chụp không có bóng
  thì trọng số và phần mép sắc bằng 0: texture một kênh đọc ra A bằng 1, nên nếu không vậy thì
  bật bóng đúng lúc một lần chụp không bóng đang chạy sẽ phủ bóng kín khung. Độ mềm bằng 0 thì
  vẫn là bóng sắc, không phải tắt.
- `_ShadowLevels` được đặt cùng lúc field mới hiện, không phải lúc bắt đầu chụp, nên trong lúc
  lần chụp sau đang chạy, shader vẫn pha đúng các mức của field đang hiện.
- Bóng `Spread` (biến thể `_SHADOW_SPREAD`) chỉ cần khoảng tản: vertex shader nội suy nó từ
  `_ShadowSpreadRange` theo zoom, đổi sang texel như độ dày, rồi kẹp ở `_MaxRadius` trừ bán kính
  vành; fragment tính bóng từ chính khoảng cách đã đọc cho vành (xem
  [Lớp nền](../../README.md#bóng-tản)).

## Giới hạn

- Chỉ có nghĩa với camera orthographic.
- Scale không đồng nhất chỉ được xấp xỉ theo trục X khi đổi độ dày world sang local.
- SpriteMask trên các sprite trong nhóm không được tính khi chụp: phần sprite bị mask che vẫn
  nằm trong silhouette. Riêng viền thì bị SpriteMask cắt theo `maskInteraction`.
- Silhouette chỉ theo alpha của texture chính: texture alpha tách rời (ETC1 split alpha) không
  được tính. Với mesh, đó là `mainTexture` của material ở từng submesh, nên shader nào đọc alpha
  từ texture khác thì silhouette không theo được.
- Sprite trong nhóm ở *Draw Mode* Sliced / Tiled chưa được kiểm.
- Bóng vẽ ở sorting của viền, nên đổ lên những gì nằm dưới order đó và bị những gì nằm trên che;
  SpriteMask cắt bóng như cắt viền.