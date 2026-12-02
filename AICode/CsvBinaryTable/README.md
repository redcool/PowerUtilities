# CsvBinaryTable（PowerUtilities/AICode 独立数据表模块）

零外部依赖的通用 Unity 数据表工具：**策划用 Excel 维护 CSV → 构建期一键编译为紧凑二进制 `.bytes` → 运行期零字符串解析高速读取**。

## CSV 三行表头规范（推荐保存为 UTF-8 with BOM，防止 Windows Excel 中文乱码）

| 行号 | 含义 | 示例 |
|---|---|---|
| 第 1 行 | 中文注释（策划可读） | `编号,敌人名称,最大生命,攻击前摇,是否Boss,掉落物品ID列表` |
| 第 2 行 | 英文字段名（第 1 列默认为主键） | `id,enemyDisplayName,maxHealth,attackWindupSeconds,isBoss,dropItemIds` |
| 第 3 行 | 字段类型声明 | `int,string,int,float,bool,int[]` |
| 第 4 行起 | 正式数据行（`#` 开头整行自动忽略） | `1001,天启初级抹杀者,60,0.65,false,101\|102` |

支持类型：`int`、`float`、`string`、`bool`、`int[]`、`float[]`、`string[]`（数组元素使用 `|` 分隔，避免与 CSV 逗号冲突）。

## Unity 编辑器入口
菜单：`PowerUtilities/AICode/CSV Binary Table Converter`，支持一键把指定目录下的全部 `.csv` 批量转为 `.bytes` 并执行往返校验。
