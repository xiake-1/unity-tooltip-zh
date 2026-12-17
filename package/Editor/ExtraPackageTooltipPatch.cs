using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace TooltipZh
{
    // 整包未汉化的 Unity 官方 UPM 包的插件级汉化专用脚本（仿 InputPackageTooltipPatch 机制）。
    // 独立于既有补丁：不修改任何原脚本，自行向相同托管入口叠加 Harmony 处理器。
    // 覆盖包：com.unity.testtools.codecoverage / com.unity.2d.tilemap.extras / com.unity.addressables /
    //         com.unity.timeline / com.unity.test-framework / com.unity.burst。
    // 这些包的字段均带 [Tooltip]（运行时已有英文提示），故只做翻译、不做注入；
    // 与主插件处理器顺序无关：主插件只命中内建词典，未命中值原样放行。
    [InitializeOnLoad]
    static class ExtraPackageTooltipPatch
    {
        // 分类沿用插件分类开关：组件 tooltip 归 inspector。
        const string Cat = "inspector";

        static readonly Dictionary<string, string> s_CodeCoverage = new Dictionary<string, string>
        {
            { "<this will contain a list of the assemblies>", "<此处将包含程序集列表>" },
            { "Check this to enable Code Coverage. This is required in order to generate Coverage data and reports. Note that Code Coverage can affect the Editor performance.", "勾选以启用 Code Coverage。生成覆盖率数据与报告必需此项。注意 Code Coverage 可能影响编辑器性能。" },
            { "Check this to generate an HTML report.", "勾选以生成 HTML 报告。" },
            { "Check this to generate and include additional metrics in the HTML report. These currently include Cyclomatic Complexity and Crap Score calculations for each method.", "勾选以在 HTML 报告中生成并包含附加指标。目前包括每个方法的圈复杂度与 Crap Score 计算。" },
            { "Check this to generate and include the coverage history in the HTML report.", "勾选以在 HTML 报告中生成并包含覆盖率历史。" },
            { "Check this to generate coverage summary badges in SVG and PNG format.", "勾选以生成 SVG 与 PNG 格式的覆盖率摘要徽章。" },
            { "Check this to generate SonarQube, Cobertura and LCOV reports.", "勾选以生成 SonarQube、Cobertura 与 LCOV 报告。" },
            { "Check this to generate the report automatically after the Test Runner has finished running the tests or the Coverage Recording session has completed.", "勾选以在 Test Runner 运行完测试或 Coverage Recording 会话完成后自动生成报告。" },
            { "Check this to include test references to the generated coverage results and enable the 'Coverage by test methods' section in the HTML report, allowing you to see how each test contributes to the overall coverage.", "勾选以在生成的覆盖率结果中包含测试引用，并启用 HTML 报告中的 'Coverage by test methods' 一节，便于查看每个测试对总体覆盖率的贡献。" },
            { "Check this to open the coverage report automatically after it has been generated.", "勾选以在报告生成后自动打开覆盖率报告。" },
            { "Clears the coverage report history.", "清除覆盖率报告历史。" },
            { "Clears the Coverage results from previous test runs or from previous Coverage Recording sessions, for the current project.", "清除当前项目中先前测试运行或 Coverage Recording 会话的覆盖率结果。" },
            { "Click Add (+) to specify individual folders and files to exclude from coverage results. You can use globbing to filter the paths.\n\nTo remove an individual list entry, select the entry and then click Remove (-).", "点击 Add (+) 指定要从覆盖率结果中排除的单个文件夹与文件。可使用 glob 过滤路径。\n要移除单个列表项，请选择该项然后点击 Remove (-)。" },
            { "Click Add (+) to specify individual folders and files to include in coverage results. You can use globbing to filter the paths. If the list is empty, Unity includes all files in the Included Assemblies.\n\nTo remove an individual list entry, select the entry and then click Remove (-).", "点击 Add (+) 指定要包含在覆盖率结果中的单个文件夹与文件。可使用 glob 过滤路径。若列表为空，Unity 包含 Included Assemblies 中的所有文件。\n要移除单个列表项，请选择该项然后点击 Remove (-)。" },
            { "Click the dropdown to set the verbosity level for the editor and console logs.\n\nVerbose: All logs\nInfo: Logs, Warnings and Errors\nWarning: Warnings and Errors\nError: Only Errors\nOff: No logs", "点击下拉框设置编辑器与控制台日志的详细级别。\nVerbose：全部日志\nInfo：日志、警告与错误\nWarning：警告与错误\nError：仅错误\nOff：不记日志" },
            { "Click this to deselect and exclude all the assemblies.\n\nIf searching, it will apply only to the assemblies visible in the list.", "点击以取消选择并排除所有程序集。\n若正在搜索，仅对列表中可见的程序集生效。" },
            { "Click this to select and include all the assemblies in the project. This includes both the assemblies under the 'Assets' folder and packages.\n\nIf searching, it will apply only to the assemblies visible in the list.", "点击以选择并包含项目中所有程序集，包括 'Assets' 文件夹下的程序集与包。\n若正在搜索，仅对列表中可见的程序集生效。" },
            { "Click this to select and include only the assemblies under the 'Assets' folder.\n\nIf searching, it will apply only to the assemblies visible in the list.", "点击以仅选择并包含 'Assets' 文件夹下的程序集。\n若正在搜索，仅对列表中可见的程序集生效。" },
            { "Click this to select and include only the Packages' assemblies.\n\nIf searching, it will apply only to the assemblies visible in the list.", "点击以仅选择并包含 Packages 的程序集。\n若正在搜索，仅对列表中可见的程序集生效。" },
            { "Click this to view and select or deselect the assemblies.", "点击以查看并选择或取消选择程序集。" },
            { "Generates a coverage report from the last set of tests that were run in the Test Runner or from the last Coverage Recording session.", "根据 Test Runner 上次运行的测试组或上次 Coverage Recording 会话生成覆盖率报告。" },
            { "Specify the assemblies that will be included in the coverage results.\n\nClick the dropdown to view and select or deselect the assemblies.", "指定将包含在覆盖率结果中的程序集。\n点击下拉框以查看并选择或取消选择程序集。" },
            { "Specify the folder where the coverage report history is saved to. The default location is the Project's folder.\n\nClick the dropdown to open the containing folder, change the location or reset to the default location.", "指定覆盖率报告历史的保存文件夹。默认位置为项目文件夹。\n点击下拉框以打开所在文件夹、更改位置或重置为默认位置。" },
            { "Specify the folder where the coverage results and report are saved to. The default location is the Project's folder.\n\nClick the dropdown to open the containing folder, change the location or reset to the default location.", "指定覆盖率结果与报告的保存文件夹。默认位置为项目文件夹。\n点击下拉框以打开所在文件夹、更改位置或重置为默认位置。" },
            { "Specify the folder where the coverage results and report are saved to.\n\nClick this to open the containing folder, change the location or reset to the default location.", "指定覆盖率结果与报告保存到的文件夹。\n\n点击以打开所在文件夹、更改位置或重置为默认位置。" },
            { "Specify the folder where the coverage report history is saved to.\n\nClick this to open the containing folder, change the location or reset to the default location.", "指定覆盖率报告历史保存到的文件夹。\n\n点击以打开所在文件夹、更改位置或重置为默认位置。" },
            { "The Code Coverage format used when saving the results.", "保存结果时使用的 Code Coverage 格式。" },
        };

        static readonly Dictionary<string, string> s_TilemapExtras = new Dictionary<string, string>
        {
            { "Change this to adjust of the number of tiling rules.", "更改此项以调整平铺规则的数量。" },
            { "Enabling this allows you to increase the range of neighbors beyond the 3x3 box.", "启用后可将邻居范围扩大到 3x3 盒之外。" },
            { "Flags for controlling the Tile Animation.", "控制 Tile 动画的标志。" },
            { "Overrides the default Collider for the original Rule Tile.", "覆盖原始 Rule Tile 的默认 Collider。" },
            { "Overrides the default GameObject for the original Rule Tile.", "覆盖原始 Rule Tile 的默认 GameObject。" },
            { "Overrides the default Sprite for the original Rule Tile.", "覆盖原始 Rule Tile 的默认 Sprite。" },
            { "The Collider Shape generated by the Tile.", "Tile 生成的 Collider 形状。" },
            { "The Collider Type for the Tile which fits this Rule", "符合此规则的 Tile 的 Collider 类型" },
            { "The default Collider Type set when creating a new Rule.", "创建新 Rule 时设置的默认 Collider 类型。" },
            { "The default GameObject set when creating a new Rule.", "创建新 Rule 时设置的默认 GameObject。" },
            { "The default Sprite set when creating a new Rule.", "创建新 Rule 时设置的默认 Sprite。" },
            { "The GameObject for the Tile which fits this Rule.", "符合此规则的 Tile 的 GameObject。" },
            { "The maximum possible speed at which the Animation of the Tile will be played. A speed value will be randomly chosen between the minimum and maximum speed.", "Tile 动画播放的可能最大速度。速度值将在最小与最大速度之间随机选取。" },
            { "The maximum speed at which the animation is played.", "动画播放的最大速度。" },
            { "The minimum possible speed at which the Animation of the Tile will be played. A speed value will be randomly chosen between the minimum and maximum speed.", "Tile 动画播放的可能最小速度。速度值将在最小与最大速度之间随机选取。" },
            { "The minimum speed at which the animation is played.", "动画播放的最小速度。" },
            { "The number of Sprites in the animation.", "动画中的 Sprite 数量。" },
            { "The number of Sprites to randomize from.", "用于随机的 Sprite 数量。" },
            { "The Output for the Tile which fits this Rule. Each Output type has its own properties.", "符合此规则的 Tile 的 Output。每种 Output 类型有其自身属性。" },
            { "The Perlin noise factor when placing the Tile.", "放置 Tile 时的 Perlin 噪声因子。" },
            { "The randomized transform given to the Tile when placing it.", "放置 Tile 时赋予 Tile 的随机化 transform。" },
            { "The Rule Tile to override.", "要覆盖的 Rule Tile。" },
            { "The starting frame of this Animated Tile. This allows you to start the Animation from a particular Sprite in the list of Animated Sprites.", "此 Animated Tile 的起始帧。允许从 Animated Sprites 列表中的特定 Sprite 开始播放动画。" },
            { "The starting time of this Animated Tile. This allows you to start the Animation from a particular time.", "此 Animated Tile 的起始时间。允许从特定时间开始播放动画。" },
        };

        static readonly Dictionary<string, string> s_Addressables = new Dictionary<string, string>
        {
            { "All scenes in the editor build settings will have addresses generated during the build", "编辑器构建设置中的所有场景将在构建期间生成地址" },
            { "Assets in resources folders will have addresses generated during the build", "resources 文件夹中的资产将在构建期间生成地址" },
            { "Attempt to abort after the number of seconds in timeout have passed, where the UnityWebRequest has received no data. (Only applies to remote asset bundles)", "在 timeout 秒数过后若 UnityWebRequest 仍未收到数据，则尝试中止。（仅适用于远程 asset bundle）" },
            { "Deprecated in 2019.3+. Indicates whether the UnityWebRequest system should employ the HTTP/1.1 chunked-transfer encoding method. (Only applies to remote asset bundles)", "2019.3+ 已废弃。指示 UnityWebRequest 系统是否应采用 HTTP/1.1 分块传输编码方法。（仅适用于远程 asset bundle）" },
            { "If true, local asset bundles will be loaded through UnityWebRequest.", "若为 true，本地 asset bundle 将通过 UnityWebRequest 加载。" },
            { "If true, the assets in this group will be included in the build of bundles.", "若为 true，此组中的资产将包含在 bundle 构建中。" },
            { "If true, the bundle and asset provider for assets in this group will get unique provider ids and will only provide for assets in this group.", "若为 true，此组资产的 bundle 与 asset provider 将获得唯一 provider id，且仅为此组资产提供内容。" },
            { "If true, the CRC (Cyclic Redundancy Check) of the asset bundle is used to check the integrity.", "若为 true，使用 asset bundle 的 CRC（循环冗余校验）检查完整性。" },
            { "If true, the CRC (Cyclic Redundancy Check) of the asset bundle is used to check the integrity.  This can be used for both local and remote bundles.", "若为 true，使用 asset bundle 的 CRC（循环冗余校验）检查完整性。可用于本地与远程 bundle。" },
            { "If true, the Hash value of the asset bundle is used to determine if a bundle can be loaded from the local cache instead of downloaded. (Only applies to remote asset bundles)", "若为 true，使用 asset bundle 的 Hash 值判断能否从本地缓存加载而非下载。（仅适用于远程 asset bundle）" },
            { "Indicates how the internal asset name will be generated.", "指示内部资产名称的生成方式。" },
            { "Indicates the number of redirects which this UnityWebRequest will follow before halting with a “Redirect Limit Exceeded” system error. (Only applies to remote asset bundles)", "指示此 UnityWebRequest 在以 “Redirect Limit Exceeded” 系统错误停止前跟随的重定向次数。（仅适用于远程 asset bundle）" },
            { "Indicates the number of times the request will be retried.", "指示请求重试的次数。" },
            { "The path to copy asset bundles to.", "复制 asset bundle 到的路径。" },
            { "The path to load bundles from.", "加载 bundle 的路径。" },
            { "The provider type to use for loading asset bundles.", "用于加载 asset bundle 的 provider 类型。" },
            { "The provider type to use for loading assets from bundles.", "用于从 bundle 加载资产的 provider 类型。" },
        };

        static readonly Dictionary<string, string> s_Timeline = new Dictionary<string, string>
        {
            { "Enable/disable scene preview mode", "启用/禁用场景预览模式" },
            { "The source AnimationClip does not loop during playback.", "源 AnimationClip 在播放期间不循环。" },
            { "The source AnimationClip loops during playback.", "源 AnimationClip 在播放期间循环。" },
            { "This track references an external asset", "此轨道引用了外部资产" },
            { "Use the loop time setting from the source AnimationClip.", "使用源 AnimationClip 的循环时间设置。" },
        };

        static readonly Dictionary<string, string> s_TestFramework = new Dictionary<string, string>
        {
            { "Clear all test results", "清除所有测试结果" },
            { "Rerun all failed tests", "重新运行所有失败的测试" },
            { "Run all tests", "运行所有测试" },
            { "Run selected test(s)", "运行所选测试" },
        };

        static readonly Dictionary<string, string> s_Burst = new Dictionary<string, string>
        {
            { "Shows the currently selected standalone build target, can be switched in the Build Settings dialog", "显示当前选中的独立构建目标，可在 Build Settings 对话框中切换" },
        };

        // com.unity.cinemachine（1/2，其余见下一批补丁）
        static readonly Dictionary<string, string> s_Cinemachine = new Dictionary<string, string>
        {
            { "A non-zero bias will move the target position horizontally away from the center of the soft zone.", "非零偏置会使目标位置在水平方向上远离软区中心。" },
            { "A non-zero bias will move the target position vertically away from the center of the soft zone.", "非零偏置会使目标位置在垂直方向上远离软区中心。" },
            { "Allows ordering canvases to render on top or below other canvases.", "允许对画布排序，使其渲染在其他画布之上或之下。" },
            { "An active camera must be active for at least this many seconds", "活动相机必须保持活动至少这么多秒" },
            { "Automatic recentering to at-rest position", "自动回中到静止位置" },
            { "Blend curve definition", "混合曲线定义" },
            { "Camera Z roll, or tilt, in degrees.", "相机 Z 轴滚转（倾斜），以度为单位。" },
            { "Camera will avoid obstacles on these layers", "相机将避开这些层上的障碍物" },
            { "Camera will not move horizontally if the target is within this range of the position.", "若目标处于该位置在此范围内的水平距离内，相机不移动。" },
            { "Camera will not move vertically if the target is within this range of the position.", "若目标处于该位置在此范围内的垂直距离内，相机不移动。" },
            { "Camera will not rotate horizontally if the target is within this range of the position.", "若目标处于该位置在此范围内的水平距离内，相机不旋转。" },
            { "Camera will not rotate vertically if the target is within this range of the position.", "若目标处于该位置在此范围内的垂直距离内，相机不旋转。" },
            { "Controls how automatic dollying occurs.  A Follow target is necessary to use this feature.", "控制自动推拉（dollying）如何进行。使用此功能需要 Follow 目标。" },
            { "Controls how automatic recentering of the Horizontal axis is accomplished", "控制水平轴的自动回中如何进行" },
            { "Controls how automatic recentering of the Vertical axis is accomplished", "控制垂直轴的自动回中如何进行" },
            { "Controls how automatic recentering of the X axis is accomplished", "控制 X 轴的自动回中如何进行" },
            { "Controls how automatic recentering of the Y axis is accomplished", "控制 Y 轴的自动回中如何进行" },
            { "Controls how taut is the line that connects the rigs' orbits, which determines final placement on the Y axis", "控制连接各 rig 轨道的线的紧绷程度，决定 Y 轴上的最终放置" },
            { "Damping applied around corners to avoid jumps.  Higher numbers are more gradual.", "转弯处施加阻尼以避免跳变。数值越大越平缓。" },
            { "Default object for the camera children to look at (the aim target), if not specified in a child camera.  May be empty if all children specify targets of their own.", "子相机未指定时相机子级观看的默认对象（aim 目标）。若所有子级都指定了自身目标，可为空。" },
            { "Default object for the camera children wants to move with (the body target), if not specified in a child camera.  May be empty if all children specify targets of their own.", "子相机未指定时相机子级随之移动的默认对象（body 目标）。若所有子级都指定了自身目标，可为空。" },
            { "Defines the custom shape of the impact signal that will be generated.", "定义将要生成的冲击信号的自定义形状。" },
            { "Defines the roll of the path at this waypoint.  The other orientation axes are inferred from the tangent and world up.", "定义路径在此航点处的滚转。其他朝向轴由切线和世界上方推断。" },
            { "Don't take action unless occlusion has lasted at least this long.", "除非遮挡持续至少此时长，否则不采取行动。" },
            { "Duration in seconds of the attack.  Attack curve will be scaled to fit.  Must be >= 0.", "起音的持续时间（秒）。起音曲线将缩放适配。必须 >= 0。" },
            { "Duration in seconds of the central fully-scaled part of the envelope.  Must be >= 0.", "包络中央全比例部分的持续时间（秒）。必须 >= 0。" },
            { "Duration in seconds of the decay.  Decay curve will be scaled to fit.  Must be >= 0.", "衰减的持续时间（秒）。衰减曲线将缩放适配。必须 >= 0。" },
            { "Duration of the blend, in seconds", "混合的持续时间（秒）" },
            { "Enable this to perform distance calculation in 2D (ignore Z)", "启用以在 2D 中进行距离计算（忽略 Z）" },
            { "Enable this to process all impulse signals in camera space", "启用以在相机空间中处理所有冲击信号" },
            { "Float action for Z movement", "Z 轴移动的 Float 动作" },
            { "Gain to apply to the Impulse signal.  1 is normal strength.  Setting this to 0 completely mutes the signal.", "应用于 Impulse 信号的增益。1 为正常强度。设为 0 完全静音该信号。" },
            { "Hint for blending positions to and from this virtual camera", "进入和离开此虚拟相机时位置混合的提示" },
            { "Horizontal screen position for target. The camera will move to position the tracked object here.", "目标的水平屏幕位置。相机将移动以把被跟踪对象置于此。" },
            { "Horizontal screen position for target. The camera will rotate to position the tracked object here.", "目标的水平屏幕位置。相机将旋转以把被跟踪对象置于此。" },
            { "How aggressively the camera tries to frame the group. Small numbers are more responsive, rapidly adjusting the camera to keep the group in the frame.  Larger numbers give a more heavy slowly responding camera.", "相机试图将组框入画面的积极程度。数值小响应快，迅速调整相机以保持组在画面中；数值大则相机更沉重、响应更慢。" },
            { "How far away from the camera is the Canvas generated.", "生成的 Canvas 距相机多远。" },
            { "How far behind the hand the camera will be placed", "相机将放置在手后多远" },
            { "How far to project the object detection ray", "物体检测射线投影多远" },
            { "How long it takes to reach destination once recentering has started.", "回中开始后到达目的地所需时间。" },
            { "How long the secondary reaction lasts.", "二次反应持续多久。" },
            { "How long to wait (in seconds) before activating the next virtual camera in the list (if any)", "激活列表中下一个虚拟相机（若有）前等待多久（秒）" },
            { "How much time it takes for the aim to catch up to the target's rotation", "aim 追上目标旋转所需时间" },
            { "How much time it takes for the position to catch up to the target's position", "位置追上目标位置所需时间" },
            { "How much weight to give the target when averaging.  Cannot be negative", "求平均时赋予目标的权重。不能为负" },
            { "How the impulse travels through space and time.", "冲击如何在时空之中传播。" },
            { "How to adjust the camera to get the desired framing.  You can zoom, dolly in/out, or do both.", "如何调整相机以获得 desired 构图。可以 zoom、推拉（dolly in/out）或两者兼用。" },
            { "How to blend to the next virtual camera in the list (if any)", "如何混合到列表中下一个虚拟相机（若有）" },
            { "How to handle differences between image aspect and screen aspect", "如何处理图像宽高比与屏幕宽高比之间的差异" },
            { "How to interpret the Path Position.  If set to Path Units, values are as follows: 0 represents the first waypoint on the path, 1 is the second, and so on.  Values in-between are points on the path in between the waypoints.  If set to Distance, then Path Position represents distance along the path.", "如何解释 Path Position。设为 Path Units 时：0 表示路径第一个航点，1 为第二个，依此类推；中间值为航点之间的路径点。设为 Distance 时，Path Position 表示沿路径的距离。" },
            { "How to interpret the start time", "如何解释起始时间" },
            { "If PriorityBoost, this amount will be added to the virtual camera's priority", "若为 PriorityBoost，此量将加到虚拟相机的优先级上" },
            { "If adjusting FOV, will not set the FOV higher than this.", "若调整 FOV，不会将其设置得高于此值。" },
            { "If adjusting FOV, will not set the FOV lower than this.", "若调整 FOV，不会将其设置得低于此值。" },
            { "If adjusting Orthographic Size, will not set it higher than this.", "若调整 Orthographic Size，不会设置得高于此值。" },
            { "If adjusting Orthographic Size, will not set it lower than this.", "若调整 Orthographic Size，不会设置得低于此值。" },
            { "If checked, Camera transform will not be controlled by this virtual camera", "若勾选，Camera transform 不受此虚拟相机控制" },
            { "If checked, X and Y scale are synchronized", "若勾选，X 与 Y 缩放同步" },
            { "If checked, all storyboards are globally muted", "若勾选，所有 storyboard 全局静音" },
            { "If checked, camera choice will be randomized if multiple cameras are equally desirable.  Otherwise, child list order and child camera priority will be used.", "若勾选，多个相机同等理想时随机选择相机；否则使用子级列表顺序与子相机优先级。" },
            { "If checked, movement along the Y axis will be ignored for lookahead calculations", "若勾选，lookahead 计算忽略 Y 轴移动" },
            { "If checked, signal amplitude scaling will also be applied to the time envelope of the signal.  Stronger signals will last longer.", "若勾选，信号幅度缩放也应用于信号的时间包络。更强的信号持续更久。" },
            { "If checked, signal amplitude will be multiplied by the mass of the impacting object", "若勾选，信号幅度乘以撞击物体的质量" },
            { "If checked, signal amplitude will be multiplied by the speed of the impacting object", "若勾选，信号幅度乘以撞击物体的速度" },
            { "If checked, signal direction will be affected by the direction of impact", "若勾选，信号方向受撞击方向影响" },
            { "If checked, the specified image will be displayed as an overlay over the virtual camera's output", "若勾选，指定图像将作为叠加层显示在虚拟相机输出之上" },
            { "If checked, then the amplitude and frequency will not be randomized.", "若勾选，幅度与频率不随机化。" },
            { "If checked, then the axis will wrap around at the min/max values, forming a loop", "若勾选，轴在最小/最大值处回绕，形成循环" },
            { "If checked, then the path ends are joined to form a continuous loop.", "若勾选，路径两端相接形成连续循环。" },
            { "If checked, then then soft zone will be unlimited in size.", "若勾选，软区尺寸不限。" },
            { "If checked, will enable automatic recentering of the axis. If unchecked, recenting is disabled.", "若勾选，启用该轴的自动回中；不勾选则禁用回中。" },
            { "If no user input has been detected on the axis, the axis will wait this long in seconds before recentering.", "若该轴未检测到用户输入，轴将等待此时长（秒）后回中。" },
            { "If playing a timeline, start at this time", "若播放 timeline，从此时间开始" },
            { "If set, Input Actions will be auto-enabled at start", "若设置，Input Actions 将在启动时自动启用" },
            { "If set, only triggers generated by objects with this tag will be considered", "若设置，仅考虑此标签对象生成的触发器" },
            { "If true, then duration is infinite.", "若为 true，持续时间无限。" },
            { "Impulse events generated here will appear on the channels included in the mask.", "此处生成的 Impulse 事件将出现在掩码包含的信道上。" },
            { "Impulse events on channels not included in the mask will be ignored.", "掩码未包含信道上的 Impulse 事件将被忽略。" },
            { "Increase this value to soften the aggressiveness of the follow-zoom.  Small numbers are more responsive, larger numbers give a more heavy slowly responding camera.", "增大此值以缓和 follow-zoom 的积极程度。数值小响应快，数值大则相机更沉重、响应更慢。" },
            { "Input channel to spoof for X axis", "X 轴要伪装的输入信道" },
            { "Input channel to spoof for Y axis", "Y 轴要伪装的输入信道" },
            { "Legacy mode only: Defines the signal that will be generated.", "仅 Legacy 模式：定义将要生成的信号。" },
            { "Legacy mode only: How the signal direction behaves as the listener moves away from the origin.", "仅 Legacy 模式：听者远离原点时信号方向的行为。" },
            { "Legacy mode only: How to fit the signal into the envelope time", "仅 Legacy 模式：如何将信号适配到包络时间" },
            { "Legacy mode only: Randomize the signal start time", "仅 Legacy 模式：随机化信号起始时间" },
            { "Legacy mode only: This defines how the signal will dissipate with distance beyond the impact radius.", "仅 Legacy 模式：定义信号超出撞击半径后如何随距离消散。" },
            { "Lens Name", "镜头名称" },
            { "Lower limit for the FOV that this behaviour will generate.", "此行为生成的 FOV 下限。" },
            { "Lowering this value relaxes the camera's attention to the Follow target (normal = 1)", "降低此值可放松相机对 Follow 目标的关注（正常 = 1）" },
            { "Lowering this value relaxes the camera's attention to the LookAt target (normal = 1)", "降低此值可放松相机对 LookAt 目标的关注（正常 = 1）" },
            { "Move the cart with this speed along the path.  The value is interpreted according to the Position Units setting.", "以此速度沿路径移动小车。值按 Position Units 设置解释。" },
            { "Multiply the input by this amount prior to processing.  Controls the input power.", "处理前将输入乘以此量。控制输入功率。" },
            { "No Impulse evemts will be generated for collisions with objects having these tags", "与具有这些标签物体的碰撞不会生成 Impulse 事件" },
            { "Noise definition for X-axis", "X 轴噪声定义" },
            { "Noise definition for Y-axis", "Y 轴噪声定义" },
            { "Noise definition for Z-axis", "Z 轴噪声定义" },
            { "Normalized curve defining the shape of the end of the envelope.  If blank a default curve will be used", "定义包络尾部形状的归一化曲线。留空则使用默认曲线" },
            { "Normalized curve defining the shape of the start of the envelope.  If blank a default curve will be used", "定义包络首部形状的归一化曲线。留空则使用默认曲线" },
            { "Object for the camera children to look at (the aim target).", "相机子级观看的对象（aim 目标）。" },
            { "Object for the camera children wants to move with (the body target).", "相机子级随之移动的对象（body 目标）。" },
            { "Objects on these layers will be detected", "这些层上的物体将被检测" },
            { "Objects on these layers will never obstruct view of the target", "这些层上的物体永远不会遮挡目标视野" },
            { "Obsolete - no longer used", "已废弃 - 不再使用" },
            { "Obstacles closer to the target than this will be ignored", "比此值更靠近目标的障碍物将被忽略" },
            { "Obstacles with this tag will be ignored.  It is a good idea to set this field to the target's tag", "具有此标签的障碍物将被忽略。建议将此字段设为目标的标签" },
            { "Offset the camera's position by this much (camera space)", "将相机位置偏移此量（相机空间）" },
            { "Offset, in current position units, from the closest point on the path to the follow target", "以当前位置单位，从路径上最近点到 follow 目标的偏移" },
            { "Only collisions with objects on these layers will generate Impulse events", "仅与这些层物体的碰撞生成 Impulse 事件" },
            { "Only triggers generated by objects on these layers will be considered", "仅考虑这些层物体生成的触发器" },
            { "Pan the camera by this much", "将相机平移此量" },
            { "Path samples per waypoint.  This is used for calculating path distances.", "每航点的路径采样数。用于计算路径距离。" },
            { "Position in path-local space", "路径局部空间中的位置" },
            { "Repeat the action for all subsequent trigger entries", "对所有后续触发器条目重复该动作" },
            { "Roll the camera by this much", "将相机滚转此量" },
            { "Scale the zoom by this amount (normal = 1)", "将 zoom 缩放的此倍数（正常 = 1）" },
            { "Search up to this many waypoints on either side of the current position.  Use 0 for Entire path.", "在当前位置两侧最多搜索此数量的航点。0 表示整条路径。" },
            { "Secondary shake that will be triggered by the primary impulse.", "由主冲击触发的二次抖动。" },
            { "Sensitivity multiplier for x-axis", "x 轴灵敏度乘数" },
            { "Sensitivity multiplier for y-axis", "y 轴灵敏度乘数" },
            { "Set this to limit how close to the target the camera can get.", "设置此项以限制相机可接近目标的程度。" },
            { "Set this to limit how far from the target the camera can get.", "设置此项以限制相机可远离目标的程度。" },
            { "Shape of the blend curve", "混合曲线的形状" },
            { "Shape of the impact signal", "冲击信号的形状" },
            { "Skip this many trigger entries before taking action", "采取行动前跳过这么多触发器条目" },
            { "Smoothing to apply to obstruction resolution.  Nearest camera point is held for at least this long", "施加于遮挡解决的平滑。最近相机点至少保持此时长" },
            { "Specifies how close the camera can get to obstacles", "指定相机可接近障碍物的程度" },
            { "Specifies which shoulder (left, right, or in-between) the camera is on", "指定相机处于哪个肩位（左、右或之间）" },
            { "The 2D shape within which the camera is to be contained", "相机将被约束于其中的 2D 形状" },
            { "The Horizontal axis.  Value is -180..180.  Controls the horizontal orientation", "水平轴。值为 -180..180。控制水平朝向" },
            { "The Radial axis.  Value is the base radius of the orbits", "径向轴。值为轨道的基础半径" },
            { "The Vertical axis.  Value is -90..90. Controls the vertical orientation", "垂直轴。值为 -90..90。控制垂直朝向" },
            { "The Vertical axis.  Value is 0..1.  0.5 is the middle rig.  Chooses how to blend the child rigs", "垂直轴。值为 0..1。0.5 为中间 rig。选择如何混合子 rig" },
            { "The Vertical axis.  Value is 0..1.  Chooses how to blend the child rigs", "垂直轴。值为 0..1。选择如何混合子 rig" },
            { "The amount of time in seconds it takes to accelerate to a higher speed", "加速到更高速度所需的时间（秒）" },
            { "The amount of time in seconds it takes to decelerate to a lower speed", "减速到更低速度所需的时间（秒）" },
            { "The amplitude of the noise for this channel.  Larger numbers vibrate higher.", "此信道噪声的幅度。数值越大振动越高。" },
            { "The array containing Preset definitions, for nonphysical cameras", "包含 Preset 定义的数组，用于非物理相机" },
            { "The array containing Preset definitions, for physical cameras", "包含 Preset 定义的数组，用于物理相机" },
            { "The array containing explicitly defined blends between two Virtual Cameras", "包含两个 Virtual Camera 之间显式定义混合的数组" },
            { "The blend which is used if you don't explicitly define a blend between two Virtual Camera children", "若未显式定义两个 Virtual Camera 子级之间的混合，则使用此混合" },
            { "The blend which is used if you don't explicitly define a blend between two Virtual Cameras", "若未显式定义两个 Virtual Camera 之间的混合，则使用此混合" },
            { "The bounding box of the targets should occupy this amount of the screen space.  1 means fill the whole screen.  0.5 means fill half the screen, etc.", "目标的包围盒应占据屏幕空间的此比例。1 表示铺满全屏，0.5 表示铺满半屏，依此类推。" },
            { "The color of the path itself when it is active in the editor", "路径本身在编辑器中活动时的颜色" },
            { "The color of the path itself when it is inactive in the editor", "路径本身在编辑器中非活动时的颜色" },
            { "The confiner can operate using a 2D bounding shape or a 3D bounding volume", "confiner 可使用 2D 边界形状或 3D 边界体积运行" },
            { "The current value of the axis.", "轴的当前值。" },
            { "The definition of Forward.  Camera will follow behind.", "Forward 的定义。相机将跟随其后。" },
            { "The distance along the camera axis that will be maintained from the Follow target", "沿相机轴与 Follow 目标保持的距离" },
            { "The distance vector that the transposer will attempt to maintain from the Follow target", "transposer 将尝试与 Follow 目标保持的距离向量" },
            { "The frequency of noise for this channel.  Higher magnitudes vibrate faster.", "此信道噪声的频率。量值越大振动越快。" },
            { "The full hash of the animation state", "动画状态的完整哈希" },
            { "The image to display", "要显示的图像" },
            { "The maximum distance away the target that this behaviour is allowed to move the camera.", "此行为允许相机远离目标的最大距离。" },
            { "The maximum distance toward the target that this behaviour is allowed to move the camera.", "此行为允许相机靠近目标的最大距离。" },
            { "The maximum value for the axis", "轴的最大值" },
            { "The minimum length of time (in seconds) to keep a virtual camera active", "保持虚拟相机活动的最短时间（秒）" },
            { "The minimum value for the axis", "轴的最小值" },
            { "The opacity of the image.  0 is transparent, 1 is opaque", "图像的不透明度。0 为透明，1 为不透明" },
            { "The path to follow", "要跟随的路径" },
            { "The path to which the camera will be constrained.  This must be non-null.", "相机将被约束于其上的路径。此项必须非空。" },
            { "The position along the path at which the cart will be placed.  This can be animated directly or, if the velocity is non-zero, will be updated automatically.  The value is interpreted according to the Position Units setting.", "小车将放置于路径上的位置。可直接动画，或在速度非零时自动更新。值按 Position Units 设置解释。" },
            { "The radius and height of the three orbiting rigs.", "三个环绕 rig 的半径与高度。" },
            { "The radius of the target, used for calculating the bounding box.  Cannot be negative", "目标的半径，用于计算包围盒。不能为负" },
            { "The raw signal shape along the X axis", "沿 X 轴的原始信号形状" },
            { "The raw signal shape along the Y axis", "沿 Y 轴的原始信号形状" },
            { "The raw signal shape along the Z axis", "沿 Z 轴的原始信号形状" },
            { "The render mode of the canvas on which the storyboard is drawn.", "绘制 storyboard 所用画布的渲染模式。" },
            { "The screen-space position at which to display the image.  Zero is center", "显示图像的屏幕空间位置。零为中心" },
            { "The screen-space rotation to apply to the image", "施加于图像的屏幕空间旋转" },
            { "The screen-space scaling to apply to the image", "施加于图像的屏幕空间缩放" },
            { "The set of instructions for enabling child cameras.", "启用子相机的指令集合。" },
            { "The settings that control how the path will appear in the editor scene view.", "控制路径在编辑器场景视图中如何显示的设置。" },
            { "The shot width to maintain, in world units, at target distance.", "在目标距离处保持的镜头宽度（世界单位）。" },
            { "The signal will have no effect outside this radius surrounding the impact point.", "信号在撞击点周围此半径之外无效果。" },
            { "The state machine whose state changes will drive this camera's choice of active child", "其状态变化驱动此相机选择活动子级的状态机" },
            { "The target object on which to operate.  If null, then the current behaviour/GameObject will be used", "要操作的目标对象。若为空，则使用当前 behaviour/GameObject" },
            { "The target to use if Focus Tracks Target is set to Custom Target", "若 Focus Tracks Target 设为 Custom Target，则使用此目标" },
            { "The virtual camera to activate when the animation state becomes active", "动画状态变为活动时要激活的虚拟相机" },
            { "The virtual camera to activate when this instruction becomes active", "此指令变为活动时要激活的虚拟相机" },
            { "The volume within which the camera is to be contained", "相机将被约束于其中的体积" },
            { "The way in which the Collider will attempt to preserve sight of the target.", "Collider 将尝试保持目标可见的方式。" },
            { "The waypoints that define the path.  They will be interpolated using a bezier curve.", "定义路径的航点。将使用贝塞尔曲线插值。" },
            { "The weight of the eighth tracked camera", "第八个跟踪相机的权重" },
            { "The weight of the fifth tracked camera", "第五个跟踪相机的权重" },
            { "The weight of the first tracked camera", "第一个跟踪相机的权重" },
            { "The weight of the fourth tracked camera", "第四个跟踪相机的权重" },
            { "The weight of the group member at index 0", "索引 0 处组成员的权重" },
            { "The weight of the group member at index 1", "索引 1 处组成员的权重" },
            { "The weight of the group member at index 2", "索引 2 处组成员的权重" },
            { "The weight of the group member at index 3", "索引 3 处组成员的权重" },
            { "The weight of the group member at index 4", "索引 4 处组成员的权重" },
            { "The weight of the group member at index 5", "索引 5 处组成员的权重" },
            { "The weight of the group member at index 6", "索引 6 处组成员的权重" },
            { "The weight of the group member at index 7", "索引 7 处组成员的权重" },
            { "The weight of the second tracked camera", "第二个跟踪相机的权重" },
            { "The weight of the seventh tracked camera", "第七个跟踪相机的权重" },
            { "The weight of the sixth tracked camera", "第六个跟踪相机的权重" },
            { "The weight of the third tracked camera", "第三个跟踪相机的权重" },
            { "The width of the railroad-tracks that are drawn to represent the path", "绘制以表示路径的铁轨宽度" },
            { "This Post-Processing profile will be applied whenever this virtual camera is live", "只要此虚拟相机处于活动状态，就应用此 Post-Processing profile" },
            { "This event fires when the virtual camera goes Live", "虚拟相机转为 Live 时触发此事件" },
            { "This event will be invoked", "将调用此事件" },
            { "This event will fire whenever a virtual camera goes live and there is no blend", "只要虚拟相机转为活动且无混合，就触发此事件" },
            { "This is the asset which contains custom settings for specific child blends", "这是包含特定子级混合自定义设置的资产" },
            { "This is the camera focal length in mm", "这是相机焦距（mm）" },
            { "This profile will be applied whenever this virtual camera is live", "只要此虚拟相机处于活动状态，就应用此 profile" },
            { "Tilt the camera by this much", "将相机倾斜此量" },
            { "Triggers generated by objects with this tag will be ignored", "具有此标签的对象生成的触发器将被忽略" },
            { "Upper limit for the FOV that this behaviour will generate.", "此行为生成的 FOV 上限。" },
            { "Vector2 action for XY movement", "XY 移动的 Vector2 动作" },
            { "Vertical screen position for target, The camera will move to position the tracked object here.", "目标的垂直屏幕位置。相机将移动以把被跟踪对象置于此。" },
            { "Vertical screen position for target, The camera will rotate to position the tracked object here.", "目标的垂直屏幕位置。相机将旋转以把被跟踪对象置于此。" },
            { "Wait this many seconds before activating a new child camera", "激活新子相机前等待这些秒数" },
            { "What action to take", "要采取的动作" },
            { "What screen dimensions to consider when framing.  Can be Horizontal, Vertical, or both", "构图时考虑哪些屏幕尺寸。可为水平、垂直或两者" },
            { "When blending from this camera", "从此相机混合时" },
            { "When blending to this camera", "混合到此相机时" },
            { "When enabled, the child vcams will cycle indefinitely instead of just stopping at the last one", "启用时，子 vcam 将无限循环，而非停在最后一个" },
            { "When enabled, the current child camera and blend will be indicated in the game window, for debugging", "启用时，将在游戏窗口中指示当前子相机与混合，便于调试" },
            { "When rotating the camera, offset the camera's pivot position by this much (camera space)", "旋转相机时，将相机枢轴位置偏移此量（相机空间）" },
            { "When this virtual camera goes Live, attempt to force the position to be the same as the current position of the Unity Camera", "此虚拟相机转为 Live 时，尝试强制位置与 Unity Camera 当前位置一致" },
            { "When to apply the adjustment", "何时应用调整" },
            { "When to apply the offset", "何时应用偏移" },
            { "When to move the cart, if Velocity is non-zero", "若 Velocity 非零，何时移动小车" },
            { "When to update the group's transform based on the position of the group members", "何时基于组成员位置更新组的 transform" },
            { "Which layer in the target state machine to observe", "观察目标状态机中的哪个层" },
            { "Wipe the image on and off horizontally", "水平擦除图像的显示与隐藏" },
        };

        static readonly Dictionary<string, string> s_LegacyInputHelpers = new Dictionary<string, string>
        {
            { "Amount of the controller's rotation to apply to the elbow", "施加到肘部的控制器旋转量" },
            { "Arm models that the transition arm model can blend to when receiving the event corresponding to the transition", "过渡手臂模型在收到对应过渡事件时可混合到的手臂模型" },
            { "Camera Height to be used when in Device tracking space.", "在 Device 跟踪空间中使用的相机高度。" },
            { "Exponent applied to the joint shift ratio to control the curve of the shift", "施加到关节偏移比的指数，控制偏移曲线" },
            { "Exponent applied to the joint shift ratio to control the curve of the shift.", "施加到关节偏移比的指数，控制偏移曲线。" },
            { "GameObject to move to desired height off the floor (defaults to this object if none provided).", "移动到离地面期望高度的 GameObject（未提供时默认为此对象）。" },
            { "If true, the root of the pose is locked to the local position of the player's neck", "若为 true，姿态根部锁定到玩家颈部的本地位置" },
            { "Offset applied to the elbow position as the controller is rotated upwards", "控制器向上旋转时施加到肘部位置的偏移" },
            { "Portion of controller rotation applied to the elbow joint", "施加到肘关节的控制器旋转比例" },
            { "Portion of controller rotation applied to the elbow joint when the controller is backwards", "控制器朝后时施加到肘关节的控制器旋转比例" },
            { "Portion of controller rotation applied to the elbow joint when the controller is backwards.", "控制器朝后时施加到肘关节的控制器旋转比例。" },
            { "Portion of controller rotation applied to the elbow joint.", "施加到肘关节的控制器旋转比例。" },
            { "Portion of controller rotation applied to the shoulder joint", "施加到肩关节的控制器旋转比例" },
            { "Portion of controller rotation applied to the shoulder joint when the controller is backwards", "控制器朝后时施加到肩关节的控制器旋转比例" },
            { "Portion of controller rotation applied to the shoulder joint when the controller is backwards.", "控制器朝后时施加到肩关节的控制器旋转比例。" },
            { "Portion of controller rotation applied to the shoulder joint.", "施加到肩关节的控制器旋转比例。" },
            { "Portion of controller rotation applied to the wrist joint", "施加到腕关节的控制器旋转比例" },
            { "Portion of controller rotation applied to the wrist joint when the controller is backwards", "控制器朝后时施加到腕关节的控制器旋转比例" },
            { "Portion of controller rotation applied to the wrist joint when the controller is backwards.", "控制器朝后时施加到腕关节的控制器旋转比例。" },
            { "Portion of controller rotation applied to the wrist joint.", "施加到腕关节的控制器旋转比例。" },
            { "Set if the XR experience is Room Scale or Stationary.", "设置 XR 体验是 Room Scale 还是 Stationary。" },
            { "Sets the type of tracking origin to use for this Rig. Tracking origins identify where 0,0,0 is in the world of tracking.", "设置此 Rig 使用的跟踪原点类型。跟踪原点标识跟踪世界中 0,0,0 的位置。" },
            { "The Controller position relative to the users head", "控制器相对于用户头部的位置" },
            { "The Device to read tracking data from", "读取跟踪数据的设备" },
            { "The Elbow's Position relative to the users head", "肘部相对于用户头部的位置" },
            { "The Wrist's Position relative to the users head", "腕部相对于用户头部的位置" },
            { "The current arm model ", "当前手臂模型 " },
            { "The end point on the device to read tracking data from", "设备上读取跟踪数据的端点" },
            { "The min/max angle of the controller before starting to lerp towards the shifted joint ratios", "控制器开始向偏移关节比例 lerp 前的最小/最大角度" },
            { "The source of angular velocity which is used to transition to queued arm models", "用于过渡到排队手臂模型的角速度源" },
            { "The source of head position data used by the arm model", "手臂模型使用的头部位置数据源" },
            { "The source of the 3dof controller data", "3dof 控制器数据源" },
            { "What the user wants the tracking origin mode to be", "用户希望采用的跟踪原点模式" },
            { "When this is set, the Tracked Pose Driver will use the original position of the object as a reference. This option will be deprecated in future releases", "设置后，Tracked Pose Driver 将使用对象的原始位置作为参考。此选项将在未来版本中弃用" },
            { "Whether Rotation or Position, or Both are applied from the source pose", "从源姿态应用 Rotation 或 Position，或两者" },
            { "Whether the Tracked Pose Driver updates in update, and/or just before rendering", "Tracked Pose Driver 是在 update 中更新，和/或仅在渲染前更新" },
            { "[Optional] when a PoseProvider object is attached here, the pose provider will be used as the data source, not the Device/Pose settings on the Tracked Pose Driver", "[可选] 当此处附加 PoseProvider 对象时，将使用 pose provider 作为数据源，而非 Tracked Pose Driver 上的 Device/Pose 设置" },
        };

        static readonly Dictionary<string, string> s_Purchasing = new Dictionary<string, string>
        {
            { "Button that triggers purchase.", "触发购买的按钮。" },
            { "Consume successful purchases immediately.", "立即消费成功的购买。" },
            { "Consume the product immediately after a successful purchase.", "成功购买后立即消费该产品。" },
            { "Event fired after a failed purchase of this product.", "此产品购买失败后触发的事件。" },
            { "Event fired after a restore transactions.", "恢复交易后触发的事件。" },
            { "Event fired after a successful fetching the product information from the store.", "成功从商店获取产品信息后触发的事件。" },
            { "Event fired after a successful fetching the products from the store.", "成功从商店获取产品后触发的事件。" },
            { "Event fired after a successful purchase of this product.", "此产品成功购买后触发的事件。" },
            { "Preserve this GameObject when a new scene is loaded.", "加载新场景时保留此 GameObject。" },
            { "The type of this button, can be either a purchase or a restore button.", "此按钮的类型，可为购买或恢复按钮。" },
            { "[Optional] Displays the localized description from the app store.", "[可选] 显示应用商店的本地化描述。" },
            { "[Optional] Displays the localized price from the app store.", "[可选] 显示应用商店的本地化价格。" },
            { "[Optional] Displays the localized title from the app store.", "[可选] 显示应用商店的本地化标题。" },
        };

        static readonly Dictionary<string, string> s_Splines = new Dictionary<string, string>
        {
            { "Spline Move Tool", "Spline 移动工具" },
            { "Spline Rotate Tool", "Spline 旋转工具" },
            { "Spline Scale Tool", "Spline 缩放工具" },
            { "Tangents are calculated using the previous and next knot positions.", "切线使用上一个与下一个结点位置计算。" },
            { "Tangents are not used. A linear knot tries to connect to another by a path with no curvature.", "不使用切线。线性结点尝试以无曲率的路径连接到另一个结点。" },
            { "Toggle Tool Handle Rotation\n\nTool handles are in active element's parent's rotation.", "切换工具手柄旋转\n\n工具手柄处于活动元素父级的旋转中。" },
            { "Toggle Tool Handle Rotation\n\nTool handles are in active element's rotation.", "切换工具手柄旋转\n\n工具手柄处于活动元素的旋转中。" },
            { "Toggle Tool Handle Rotation\n\nTool handles are in global rotation.", "切换工具手柄旋转\n\n工具手柄处于全局旋转中。" },
            { "Toggle Tool Handle Rotation\n\nTool handles are in the active object's rotation.", "切换工具手柄旋转\n\n工具手柄处于活动对象的旋转中。" },
            { "Visual settings for handles", "手柄的视觉设置" },
        };

        static readonly Dictionary<string, string> s_ServicesCore = new Dictionary<string, string>
        {
            { "Choose the environment name to pass in the initialization options. You can configure environments in the unity dashboard.", "选择要传入初始化选项的环境名称。可在 Unity Dashboard 中配置环境。" },
            { "This will attempt to initialize the services in Start().", "这将尝试在 Start() 中初始化服务。" },
            { "Unique local identifier for the custom set of services. Used as the key in the registries dictionary.", "自定义服务集合的唯一本地标识符。用作 registries 字典的键。" },
            { "Use this to set a custom environment in the initialization options. Defaults to the environment defined in the project settings or production.", "用于在初始化选项中设置自定义环境。默认为项目设置或 production 中定义的环境。" },
            { "Use this to setup a custom services registry. All services in a registry are unique.", "用于设置自定义服务注册表。注册表中的所有服务均唯一。" },
        };

        static readonly Dictionary<string, string> s_AdaptivePerformance = new Dictionary<string, string>
        {
            { "Determines if the Adaptive Performance Manager instance is responsible for creating and destroying the appropriate loader instance.", "决定 Adaptive Performance Manager 实例是否负责创建与销毁相应的 loader 实例。" },
            { "Determines if the Adaptive Performance Manager instance is responsible for starting and stopping subsystems for the active loader instance.", "决定 Adaptive Performance Manager 实例是否负责为活动 loader 实例启动与停止子系统。" },
            { "Enable this to automatically start up Adaptive Performance at runtime.", "启用以在运行时自动启动 Adaptive Performance。" },
            { "List of Adaptive Performance Loader instances arranged in desired load order.", "按期望加载顺序排列的 Adaptive Performance Loader 实例列表。" },
        };

        // 各包表合并为单一查找表（O(1)）；保留分表便于按包维护。
        static readonly Dictionary<string, string> s_Merged = Merge(
            s_CodeCoverage, s_TilemapExtras, s_Addressables, s_Timeline, s_TestFramework, s_Burst, s_Cinemachine,
            s_LegacyInputHelpers, s_Purchasing, s_Splines, s_ServicesCore, s_AdaptivePerformance);

        static Dictionary<string, string> Merge(params Dictionary<string, string>[] tables)
        {
            var merged = new Dictionary<string, string>();
            foreach (var t in tables)
                foreach (var pair in t)
                    merged[pair.Key] = pair.Value;
            return merged;
        }

        static ExtraPackageTooltipPatch()
        {
            Install();
        }

        static void Install()
        {
            try
            {
                // 与主插件同法：运行时 LoadFrom 包内 0Harmony，不新增程序集引用。
                var pkg = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(ExtraPackageTooltipPatch).Assembly);
                string root = pkg?.resolvedPath ?? "Packages/com.xiake-1.unity-tooltip-zh";
                var dll = Path.Combine(root, "Libs", "0Harmony.dll");
                var harmony = Assembly.LoadFrom(dll).GetType("HarmonyLib.Harmony", true);
                var instance = Activator.CreateInstance(harmony, "com.xiake-1.unity-tooltip-zh.extra-packages");
                var create = harmony.GetMethod("CreateProcessor", new[] { typeof(MethodBase) });
                if (create == null) throw new MissingMethodException("Harmony.CreateProcessor");

                int count = 0;
                var editor = typeof(UnityEditor.Editor).Assembly;

                var propGetter = typeof(UnityEditor.SerializedProperty)
                    .GetProperty("tooltip", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetGetMethod(true);
                if (Patch(instance, create, propGetter, nameof(PropPostfix), false)) count++;

                var contentGetter = typeof(GUIContent).GetProperty("tooltip")?.GetGetMethod();
                if (Patch(instance, create, contentGetter, nameof(ContentPostfix), false)) count++;

                var show = editor.GetType("UnityEditor.TooltipView")?.GetMethod("Show",
                    BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                    null, new[] { typeof(string), typeof(Rect), editor.GetType("UnityEditor.GUIView", true) }, null);
                if (Patch(instance, create, show, nameof(ShowPrefix), true)) count++;

                Debug.Log("[TooltipZh] extra-package patches applied: " + count + "/3");
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[TooltipZh] extra-package patch initialization failed: " + ex.GetBaseException().Message);
            }
        }

        static bool Patch(object harmony, MethodInfo createProc, MethodBase original, string handlerName, bool prefix)
        {
            if (original == null) return false;
            try
            {
                var proc = createProc.Invoke(harmony, new object[] { original });
                if (proc == null) return false;
                var t = proc.GetType();
                var add = t.GetMethod(prefix ? "AddPrefix" : "AddPostfix", new[] { typeof(MethodInfo) });
                var patch = t.GetMethod("Patch", Type.EmptyTypes);
                if (add == null || patch == null) return false;
                var handler = typeof(ExtraPackageTooltipPatch).GetMethod(handlerName, BindingFlags.NonPublic | BindingFlags.Static);
                if (handler == null) return false;
                add.Invoke(proc, new object[] { handler });
                patch.Invoke(proc, null);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[TooltipZh] extra-package " + handlerName + " skipped: " + ex.GetBaseException().Message);
                return false;
            }
        }

        private static void PropPostfix(ref string __result)
        {
            if (!Enabled()) return;
            __result = Localize(__result);
        }

        private static void ContentPostfix(ref string __result)
        {
            if (!Enabled()) return;
            __result = Localize(__result);
        }

        private static void ShowPrefix(ref string __0)
        {
            if (!Enabled()) return;
            __0 = Localize(__0);
        }

        static bool Enabled()
        {
            return TooltipZhPrefs.Master && TooltipZhPrefs.CatEnabled(Cat);
        }

        static string Localize(string en)
        {
            if (string.IsNullOrEmpty(en)) return en;
            return s_Merged.TryGetValue(en, out var zh) ? zh : en;
        }
    }
}
