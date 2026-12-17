# Unity-Tooltip-ZH

## 简介

Unity-Tooltip-ZH 将 Unity 编辑器中组件与属性的悬停提示（tooltip）翻译为中文，字段标签仍保持英文不变。项目基于 Unity 2022 版本开发（目标环境 2022.3.62f3c1），仅在编辑器内生效，不影响运行时。

效果示例：

![Transform 悬停提示](docs/images/transform-tooltip.png)

![Physics 悬停提示](docs/images/physics-tooltip.png)

## 安装方法

- UPM git 地址：`https://github.com/xiake-1/unity-tooltip-zh.git?path=/package#v0.6`（包名 `com.xiake-1.unity-tooltip-zh`）。
- 或将 `package/` 目录拷入项目 `Packages/` 作为嵌入式包。
- 或在 `manifest.json` 中用 `file:` 引用。

## 使用方法

- 菜单 `Window → Inspector Tooltip ZH → Enabled` 勾选即开启汉化。
- `Preferences → Tooltip ZH` 页可配置总开关与分类开关，即时生效。

![菜单开关](docs/images/menu-enabled.png)

## 开发文档

完整文档见 [docs/](docs/) 目录，索引入口：[docs/README.md](docs/README.md)。
