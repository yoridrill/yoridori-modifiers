# YM VRoid Skirt Refine

VRoid のワンピース、スカート、ロングコート裾まわりのボーン、ウェイト、PhysBone、PhysBoneCollider、必要に応じた Rotation Constraint を、ビルド時に非破壊で整えるための NDMF ツールです。

前開きコート対応も含みますが、このツールの主軸はスカート調整です。

## 使い方

1. AvatarRoot またはアバター配下の GameObject に `Yoridori Modifiers/YM VRoid Skirt Refine` を追加します。
2. 必要に応じて Inspector の設定を変更します。
3. 通常どおり VRChat SDK からビルドまたはアップロードします。

VRoid アバターでは、Hierarchy のアバターを右クリックして `Yoridori Modifiers/Add Component with VRoid Defaults/YM VRoid Skirt Refine` から追加できます。

同一アバター内で有効に使われる `YM VRoid Skirt Refine` は1つだけです。複数ある場合は Inspector に警告が表示され、ビルド時にはアバターRootに近いものが使用されます。

## 基本方針

- 元Prefabや元メッシュは直接変更せず、NDMFのビルド処理中に非破壊で処理します。
- Preset は Inspector の Settings をまとめて変更するためだけのものです。
- ビルド時の処理は Preset ではなく、Settings 内の各オプションと数値を参照して実行します。
- VRoid標準の揺れボーンが複数セットあるモデルでは、元ボーンセットは全て置き換え対象にします。ただし、このツールが追加するボーンセットは代表1セット分だけです。
- Inspector の Advanced の直上にある「アバター全体の使用数（推定）」を開くと、適用前後の使用数とモバイル上限を確認できます。初期状態では閉じており、警告は閉じたままでも表示されます。

## 自動検出

Inspector を開いたとき、未指定の Bone Extension 枠には VRoid 標準名から検出したボーンが初期値として入ります。検出は大文字小文字を区別しない部分一致です。

ワンピースは Hips 配下の `L_SkirtSide` / `R_SkirtSide` と、左右 UpperLeg 配下の `L_SkirtFront` / `L_SkirtBack` / `R_SkirtFront` / `R_SkirtBack` を探します。

ロングコートは左右 LowerLeg 配下の `L_CoatSkirtFront` / `L_CoatSkirtSide` / `L_CoatSkirtBack` / `R_CoatSkirtFront` / `R_CoatSkirtSide` / `R_CoatSkirtBack` を探します。

新規追加またはコピー直後にワンピースのボーンを自動検出できた場合のみ、One-Piece Refine が自動で有効になります。このときの初期Presetは `ショートスカート軽め` です。

Long Coat Refine はロングコートの検出結果にかかわらず無効のままです。

手動でRefineをオン/オフした場合、Presetは自動で切り替わりません。

## One-Piece Refine

ワンピースやスカート裾まわりを調整します。

### Preset

以下から選択できます。

- `ショートスカート軽め`
- `ショートスカート重め`
- `スリムロングスカート軽め`
- `スリムロングスカート重め`
- `ロングスカート軽め`
- `ロングスカート重め`
- `ロングコートに合わせる`

Presetを選ぶと、Bone Extension、Rotation Constraint、PhysBone、PhysBone ColliderなどのSettingsに推奨値が反映されます。

### Bone Extension

Front-Left、Front-Right、Side-Left、Side-Right、Back-Left、Back-Right の6房分のボーンを指定します。

`ボーン追加` を有効にすると、既存チェーンの先端側へボーンを追加し、基本的に6段構成へ揃えます。ショートスカートPresetでは初期値として無効になります。

`ボーン追加` を無効にした場合も、PhysBoneの統合Root化とボーン軸の正規化は行います。

`左右に分ける` を有効にすると、統合コンテナ `YM_VRoidSkirtRefine_OnePieceRoot` の下に `YM_OnePiece_Root_Left` と `YM_OnePiece_Root_Right` を生成し、それぞれにPhysBoneを設定してスカートを左右の手で同時に掴めるようにします。`正面の付け根に使用` が無効ならFrontも対応する左右Rootに含めて合計2個のPhysBoneを生成し、有効ならFront-LeftとFront-Rightを統合コンテナ直下へ分離して合計4個を生成します。初期値は無効です。

`Hipのウェイトを弱める` では、対象頂点のHipウェイトを揺れボーン側へ移す割合を調整できます。

### Rotation Constraint

`正面の付け根に使用` を有効にすると、Frontの1段目をUpperLegにRotation Constraintで連動させ、Frontの2段目以降は房ごとのPhysBoneで揺らします。Frontは統合Root、または左右RootのPhysBoneから除外されます。
次の行の `Weight` でFrontに使うWeightを調整できます。

### PhysBone Collider

`UpperLegに追加`、`LowerLegに追加` を有効にすると、左右の脚ボーン配下にカプセルPhysBoneColliderを追加します。追加前に、左右UpperLeg/LowerLeg配下の既存PhysBoneColliderは削除されます。

`床を追加` を有効にすると、Hipsと同階層（Armature直下）にPlane形状の床PhysBoneColliderを追加し、ワンピースの揺れボーンへ設定します。Planeは無限平面として扱われるため、Scaleは設定しません。

### PhysBone

生成される統合Root、左右Root、またはRotation Constraint下の房ごとのPhysBoneに適用するSimplified設定です。表示される数値やCurveを編集できます。

ワンピースで`ボーン追加`が有効な場合は、追加した末端ボーンより先へPhysBoneを仮想的に延ばさないよう、統合Root、左右Root、Front個別PhysBoneのすべてでEndpoint Positionをゼロにします。`ボーン追加`が無効な場合は、既存チェーンの間隔からEndpoint Positionを推定します。

## Long Coat Refine

ロングコート裾まわりを調整します。VRoidのロングコートは膝下から揺れボーンが始まるため、根本側へボーンを追加します。

### Preset

以下から選択できます。

- `ショートスカート軽め`
- `ショートスカート重め`
- `ロングスカート軽め`
- `ロングスカート重め`
- `前開き`
- `ワンピースに合わせる`

Presetを選ぶと、Bone Extension、Rotation Constraint、PhysBone、PhysBone ColliderなどのSettingsに推奨値が反映されます。

### Bone Extension

Front-Left、Front-Right、Side-Left、Side-Right、Back-Left、Back-Right の6房分のボーンを指定します。

`ボーン追加` を有効にすると、既存チェーンの根本側へボーンを追加し、基本的に6段構成へ揃えます。Front / Back の2段チェーンと Side の3段チェーンの違いを考慮して、不足分だけ根本側へ追加します。

`下3段のボーンを除く` を有効にすると、ショートスカート向けに追加Root3本だけを使い、既存のロングコート揺れボーンを削除します。

`Frontを外側へずらす` は、前開きコート向けにFrontの揺れボーンを外側かつ少し後ろへずらします。

`付け根を上へずらす` は、追加Rootの高さをUpperLeg付近へ補正する量です。`-1` で補正なし、`0` でUpperLegの高さ、`1` でUpperLegより生成UpperLegコライダー半径分上、`2` でその2倍上へ揃えます。

`Hipのウェイトを弱める` では、対象頂点のHipウェイトを揺れボーン側へ移す割合を調整できます。

`Spineのウェイトを弱める` では、対象頂点のSpineウェイトを揺れボーン側へ移す割合を調整できます。前開きコートをより上の位置から揺らしたい場合に使用します。

### Rotation Constraint

`正面の付け根に使用` を有効にすると、Frontの1段目をUpperLegにRotation Constraintで連動させ、Frontの2段目以降は房ごとのPhysBoneで揺らします。Frontは統合RootのPhysBoneから除外されます。
次の行の `Weight` でFrontに使うWeightを調整できます。

`上3段のボーンに使用` を有効にすると、追加された上3段のうち1段目をUpperLeg、3段目をLowerLegにRotation Constraintで連動させ、下3段を房ごとのPhysBoneで揺らします。この場合も統合Rootは作成しますが、統合RootにPhysBoneは付けません。
次の行の `Weight` でFront/Side/Backに使うUpperLeg側Weightを左から順に調整できます。LowerLeg側Weightは固定値です。

`FrontのLimitsを正面に向ける` を有効にすると、Frontに個別追加されるPhysBoneのLimitsだけを正面寄りに向けます。統合RootのPhysBoneには適用されません。

### PhysBone Collider

`UpperLegに追加`、`LowerLegに追加` を有効にすると、左右の脚ボーン配下にカプセルPhysBoneColliderを追加します。追加前に、左右UpperLeg/LowerLeg配下の既存PhysBoneColliderは削除されます。

### PhysBone

生成される統合Root、またはRotation Constraint下の房ごとのPhysBoneに適用するSimplified設定です。表示される数値やCurveを編集できます。

## Match

`ロングコートに合わせる` / `ワンピースに合わせる` では、合わせる相手の揺れボーンへウェイトを移し、元の揺れボーンを削除します。

両方を合わせる設定にした場合や、合わせる相手のRefineが無効な場合は動作しません。Inspectorに警告が表示されます。

## Advanced

- `Constraint Mode`
  - 追加するRotation Constraintを `VRChat Constraints` または `Unity Constraints` から選べます。
- `Verbose Log`
  - ビルド時の検出ログを詳しく出力します。

## モバイル向けビルド時の動作

Android（Quest を含む）と iOS 向けのビルドで、次の動作を選べます。PC 向けビルドと Skirt Refine の Preview には適用しません。

| 設定 | 動作 |
| --- | --- |
| 制限を超える場合は無効（初期値） | 適用後に上限を超え、かつ適用前より増える項目が1つでもあれば、Skirt Refine 全体をスキップします。 |
| 常に有効 | 上限を超えても警告を出して処理を続行します。 |
| 常に無効 | 使用数にかかわらず Skirt Refine 全体をスキップします。 |

判定には VRChat SDK のモバイル用上限を使います。対象は PhysBone 数（8）、Affected Transforms（64）、PhysBone Collider 数（16）、Collision Check Count（64）、Constraint 数（150）、Constraint Depth（50）です。Contacts は判定に含みません。

上限と同じ値なら実行します。例えば PhysBone 数が 12 → 9 に減る場合は、他の項目に問題がなければ警告を出して実行します。同時に Collision Check Count が 60 → 70 に増える場合はスキップします。

スキップ時はワンピースとロングコートの両方で、ボーン、ウェイト、PhysBone、Collider、Constraint、床判定を変更せず、アバターのビルドは続行します。処理前からある上限超過は解消されない場合があります。

Inspector はシーン上のアバターの一時コピーで使用数を推定します。別のコンポーネントや衣装を変更した場合は「再計算」で更新できます。ビルド時は、その時点のアバターで改めて判定します。前後に実行されるツールの影響で、Inspector の見積もり、ビルド時の判定、最終的な使用数が異なる場合があります。ビルド時に推定できなかった場合は警告を出し、初期設定ではスキップ、「常に有効」では処理を続行します。

## ビルド順と VRCQuestTools との併用

NDMF では `YM Arm Patch` の後、`YM Mesh Trimmer` の前に実行されます。

VRCQuestTools（VQT）は任意です。アバター直下に `VQT Platform Target Settings` がある場合は PC / Mobile の指定を優先し、Auto または未設定の場合は Unity のビルド先を参照します。

旧「VQTのKeepリストに追加する」は廃止しました。既存のアバターも初期値は「制限を超える場合は無効」です。VQT の設定は書き換えません。VQT の旧形式で Avatar Dynamics の削除を行うと、生成した PhysBone や Collider が削除される場合があります。必要に応じて [VQT の移行ガイド](https://kurotu.github.io/VRCQuestTools/ja/docs/migration-to-v3/) を確認してください。

## ライセンス

このプロジェクトは MIT License で提供されています。詳細は [../LICENSE](../LICENSE) を参照してください。
