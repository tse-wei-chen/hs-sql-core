# Compiler capabilities 2026-12-26.3

Default target profiles from SqlCapabilityMatrix.ForProvider. A dash means no declaration. See provider details below for restrictions. Regenerate with dotnet fsi tools/inventory.fsx --write after a Debug net10.0 build.

| ID | Sqlite | Postgres | MySQL | MsSqlServer | Oracle | Firebird |
|---|---|---|---|---|---|---|
| aggregate.filtered_count | Rejected | Supported | Translated | Translated | Rejected | Rejected |
| aggregate.filtered_distinct_count | Rejected | Supported | Translated | Translated | Rejected | Rejected |
| aggregate.string | Translated | Translated | Translated | Translated | Translated | Translated |
| aggregate.string.dynamic_separator | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| aggregate.string.ordering | Rejected | Supported | Supported | Rejected | Rejected | Rejected |
| ddl.truncate_table | Rejected | Supported | Supported | Supported | Supported | Rejected |
| dml.advanced | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| dml.basic | Translated | Translated | Translated | Translated | Translated | Translated |
| dml.conflict_do_nothing_any | Rejected | Translated | Rejected | Rejected | Rejected | Rejected |
| dml.delete.using | Rejected | Translated | Rejected | Translated | Rejected | Rejected |
| dml.insert_implicit_columns | Supported | Supported | Supported | Supported | Supported | Supported |
| dml.insert_select | Translated | Translated | Translated | Translated | Translated | Translated |
| dml.insert_select.cte_scope | Translated | Translated | Translated | Translated | Translated | Translated |
| dml.merge.single_row | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| dml.nested_cte_scope | Translated | Translated | Translated | Rejected | Rejected | Rejected |
| dml.returning.expression | Rejected | Translated | Rejected | Rejected | Rejected | Rejected |
| dml.returning_output | Rejected | Translated | Rejected | Rejected | Rejected | Rejected |
| dml.target_alias | Rejected | Supported | Rejected | Rejected | Rejected | Supported |
| dml.update.boolean_assignment | Translated | Translated | Translated | Rejected | Rejected | Translated |
| dml.update.from | Rejected | Translated | Rejected | Supported | Rejected | Rejected |
| dml.update_expression | Translated | Translated | Translated | Translated | Translated | Translated |
| dml.upsert_merge | Rejected | Translated | Rejected | Rejected | Rejected | Rejected |
| expression.arithmetic | Translated | Translated | Translated | Translated | Translated | Translated |
| expression.boolean_literal_source | Translated | Translated | Translated | Translated | Translated | Translated |
| expression.boolean_select | Supported | Supported | Supported | Rejected | Rejected | Supported |
| expression.cast | Translated | Translated | Translated | Translated | Translated | Translated |
| expression.concat | Supported | Supported | Translated | Rejected | Supported | Supported |
| expression.filter | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| expression.interval | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| expression.like_escape | Translated | Translated | Translated | Translated | Translated | Translated |
| expression.modulo | Supported | Supported | Supported | Supported | Translated | Translated |
| expression.unary_numeric | Translated | Translated | Translated | Translated | Translated | Translated |
| function.abbrev | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.abs | Supported | Supported | Supported | Supported | Supported | Supported |
| function.acos | Rejected | Supported | Supported | Supported | Supported | Supported |
| function.acosd | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.acosh | Rejected | Supported | Rejected | Rejected | Rejected | Supported |
| function.add_months | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.adddate | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.addtime | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.aes_decrypt | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.aes_encrypt | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.age | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.any_value | Rejected | Rejected | Supported | Rejected | Supported | Rejected |
| function.approx_count_distinct | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.approx_median | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.area | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.array_agg | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.array_append | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.array_cat | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.array_dims | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.array_fill | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.array_larger | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.array_length | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.array_lower | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.array_ndims | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.array_position | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.array_positions | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.array_prepend | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.array_remove | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.array_replace | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.array_sample | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.array_shuffle | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.array_smaller | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.array_to_json | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.array_to_string | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.array_to_tsvector | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.array_upper | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.ascii | Rejected | Supported | Supported | Supported | Supported | Rejected |
| function.ascii_char | Rejected | Rejected | Rejected | Rejected | Rejected | Supported |
| function.ascii_val | Rejected | Rejected | Rejected | Rejected | Rejected | Supported |
| function.asciistr | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.asin | Rejected | Supported | Supported | Supported | Supported | Supported |
| function.asind | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.asinh | Rejected | Supported | Rejected | Rejected | Rejected | Supported |
| function.atan | Rejected | Supported | Supported | Supported | Supported | Supported |
| function.atan2 | Rejected | Supported | Supported | Rejected | Supported | Supported |
| function.atan2d | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.atand | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.atanh | Rejected | Supported | Rejected | Rejected | Rejected | Supported |
| function.atn2 | Rejected | Rejected | Rejected | Supported | Rejected | Rejected |
| function.avg | Supported | Supported | Supported | Supported | Supported | Supported |
| function.base64_decode | Rejected | Rejected | Rejected | Rejected | Rejected | Supported |
| function.base64_encode | Rejected | Rejected | Rejected | Rejected | Rejected | Supported |
| function.bin | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.bin_and | Rejected | Rejected | Rejected | Rejected | Rejected | Supported |
| function.bin_not | Rejected | Rejected | Rejected | Rejected | Rejected | Supported |
| function.bin_or | Rejected | Rejected | Rejected | Rejected | Rejected | Supported |
| function.bin_shl | Rejected | Rejected | Rejected | Rejected | Rejected | Supported |
| function.bin_shl_rot | Rejected | Rejected | Rejected | Rejected | Rejected | Supported |
| function.bin_shr | Rejected | Rejected | Rejected | Rejected | Rejected | Supported |
| function.bin_shr_rot | Rejected | Rejected | Rejected | Rejected | Rejected | Supported |
| function.bin_to_num | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.bin_to_uuid | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.bin_xor | Rejected | Rejected | Rejected | Rejected | Rejected | Supported |
| function.bit | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.bit_and | Rejected | Supported | Supported | Rejected | Rejected | Rejected |
| function.bit_and_agg | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.bit_count | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.bit_length | Rejected | Supported | Supported | Rejected | Rejected | Supported |
| function.bit_or | Rejected | Supported | Supported | Rejected | Rejected | Rejected |
| function.bit_or_agg | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.bit_xor | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.bit_xor_agg | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.bitand | Rejected | Supported | Rejected | Rejected | Supported | Rejected |
| function.bitmap_bit_position | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.bitmap_bucket_number | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.bitor | Rejected | Supported | Rejected | Rejected | Supported | Rejected |
| function.bitxor | Rejected | Supported | Rejected | Rejected | Supported | Rejected |
| function.blob_append | Rejected | Rejected | Rejected | Rejected | Rejected | Supported |
| function.bool | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.bool_and | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.bool_or | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.bound_box | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.box | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.bpchar_larger | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.bpchar_smaller | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.broadcast | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.btrim | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.cardinality | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.cashlarger | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.cashsmaller | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.cbrt | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.center | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.changes | Supported | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.char | Supported | Supported | Rejected | Supported | Rejected | Rejected |
| function.char_to_uuid | Rejected | Rejected | Rejected | Rejected | Rejected | Supported |
| function.chartorowid | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.chr | Rejected | Supported | Rejected | Rejected | Supported | Rejected |
| function.cidr | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.circle | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.clock_timestamp | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.coalesce | Supported | Supported | Supported | Supported | Supported | Supported |
| function.coercibility | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.col_description | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.collation | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.compare_decfloat | Rejected | Rejected | Rejected | Rejected | Rejected | Supported |
| function.compose | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.compress | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.con_dbid_to_id | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.con_guid_to_id | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.con_id_to_con_name | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.con_id_to_dbid | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.con_id_to_guid | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.con_id_to_uid | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.con_name_to_id | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.con_uid_to_id | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.concat | Rejected | Supported | Supported | Supported | Supported | Rejected |
| function.concat_ws | Rejected | Supported | Supported | Supported | Rejected | Rejected |
| function.connection_id | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.conv | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.convert | Rejected | Supported | Rejected | Rejected | Supported | Rejected |
| function.convert_from | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.convert_to | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.convert_tz | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.corr | Rejected | Supported | Rejected | Rejected | Supported | Supported |
| function.cos | Rejected | Supported | Supported | Supported | Supported | Supported |
| function.cosd | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.cosh | Rejected | Supported | Rejected | Rejected | Supported | Supported |
| function.cosine_distance | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.cot | Rejected | Supported | Supported | Supported | Rejected | Supported |
| function.cotd | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.count | Supported | Supported | Supported | Supported | Supported | Supported |
| function.covar_pop | Rejected | Supported | Rejected | Rejected | Supported | Supported |
| function.covar_samp | Rejected | Supported | Rejected | Rejected | Supported | Supported |
| function.crc32 | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.crypt_hash | Rejected | Rejected | Rejected | Rejected | Rejected | Supported |
| function.cume_dist | Supported | Supported | Supported | Supported | Supported | Supported |
| function.curdate | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.current_database | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.current_role | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.current_schema | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.current_schemas | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.curtime | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.datalength | Rejected | Rejected | Rejected | Supported | Rejected | Rejected |
| function.date_add | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.date_bin | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.date_larger | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.date_smaller | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.date_sub | - | - | Supported | - | - | - |
| function.date_subtract | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.date_trunc | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.datemultirange | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.daterange | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.daterange_canonical | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.daterange_subdiff | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.datetime | Supported | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.dayname | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.dayofmonth | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.dayofweek | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.dayofyear | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.decode | Rejected | Supported | Rejected | Rejected | Supported | Rejected |
| function.decompose | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.degrees | Rejected | Supported | Supported | Supported | Rejected | Rejected |
| function.dense_rank | Supported | Supported | Supported | Supported | Supported | Supported |
| function.dexp | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.diagonal | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.diameter | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.difference | Rejected | Rejected | Rejected | Supported | Rejected | Rejected |
| function.div | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.dlog1 | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.dlog10 | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.dround | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.dtrunc | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.dump | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.elt | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.empty_blob | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.empty_clob | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.encode | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.erf | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.erfc | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.every | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.exp | Rejected | Supported | Supported | Supported | Supported | Supported |
| function.export_set | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.extractvalue | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.factorial | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.family | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.field | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.find_in_set | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.first_day | Rejected | Rejected | Rejected | Rejected | Rejected | Supported |
| function.first_value | Supported | Supported | Supported | Supported | Supported | Supported |
| function.float4 | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.float4larger | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.float4smaller | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.float8 | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.float8larger | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.float8smaller | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.floor | Rejected | Supported | Supported | Supported | Supported | Supported |
| function.format | Rejected | Supported | - | - | - | - |
| function.format_bytes | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.format_pico_time | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.format_type | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.found_rows | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.from_base64 | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.from_days | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.from_tz | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.from_unixtime | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.gcd | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.gen_random_uuid | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.gen_uuid | Rejected | Rejected | Rejected | Rejected | Rejected | Supported |
| function.get_bit | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.get_byte | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.get_current_ts_config | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.getdatabaseencoding | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.glob | Supported | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.greatest | Rejected | Supported | Supported | Rejected | Supported | Rejected |
| function.group_id | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.grouping | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.grouping_id | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.gtid_subset | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.gtid_subtract | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.has_any_column_privilege | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.has_column_privilege | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.has_database_privilege | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.has_foreign_data_wrapper_privilege | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.has_function_privilege | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.has_language_privilege | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.has_parameter_privilege | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.has_schema_privilege | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.has_sequence_privilege | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.has_server_privilege | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.has_table_privilege | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.has_tablespace_privilege | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.has_type_privilege | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.hash | Rejected | Rejected | Rejected | Rejected | Rejected | Supported |
| function.height | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.hex | Supported | Rejected | Supported | Rejected | Rejected | Rejected |
| function.hex_decode | Rejected | Rejected | Rejected | Rejected | Rejected | Supported |
| function.hex_encode | Rejected | Rejected | Rejected | Rejected | Rejected | Supported |
| function.hextoraw | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.host | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.hostmask | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.icu_version | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.if | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.iif | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.inet6_aton | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.inet6_ntoa | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.inet_aton | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.inet_merge | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.inet_ntoa | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.inet_same_family | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.initcap | Rejected | Supported | Rejected | Rejected | Supported | Rejected |
| function.inner_product | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.instr2 | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.instr4 | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.instrb | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.instrc | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.int2 | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.int2larger | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.int2smaller | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.int4 | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.int4inc | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.int4larger | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.int4multirange | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.int4range | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.int4range_canonical | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.int4range_subdiff | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.int4smaller | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.int8 | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.int8dec | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.int8inc | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.int8larger | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.int8multirange | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.int8range | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.int8range_canonical | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.int8range_subdiff | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.int8smaller | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.interval | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.interval_larger | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.interval_smaller | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.is_free_lock | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.is_ipv4 | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.is_ipv4_compat | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.is_ipv4_mapped | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.is_ipv6 | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.is_normalized | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.is_used_lock | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.is_uuid | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.isclosed | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.isdate | Rejected | Rejected | Rejected | Supported | Rejected | Rejected |
| function.isempty | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.isfinite | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.ishorizontal | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.isjson | Rejected | Rejected | Rejected | Supported | Rejected | Rejected |
| function.isnull | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.isnumeric | Rejected | Rejected | Rejected | Supported | Rejected | Rejected |
| function.isopen | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.isparallel | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.isperp | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.isvertical | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.json | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.json_agg | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.json_agg_strict | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.json_array | Rejected | Rejected | Supported | Rejected | Supported | Rejected |
| function.json_array_append | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.json_array_insert | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.json_array_length | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.json_arrayagg | Rejected | Rejected | Supported | Rejected | Supported | Rejected |
| function.json_build_array | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.json_build_object | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.json_contains | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.json_contains_path | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.json_depth | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.json_equal | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.json_error_position | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.json_extract_path | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.json_extract_path_text | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.json_group_array | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.json_group_object | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.json_insert | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.json_keys | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.json_length | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.json_merge | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.json_merge_patch | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.json_merge_preserve | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.json_mergepatch | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.json_modify | Rejected | Rejected | Rejected | Supported | Rejected | Rejected |
| function.json_object | Rejected | Supported | Supported | Rejected | Rejected | Rejected |
| function.json_object_agg | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.json_object_agg_strict | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.json_object_agg_unique | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.json_object_agg_unique_strict | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.json_objectagg | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.json_overlaps | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.json_patch | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.json_pretty | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.json_query | Rejected | Rejected | Rejected | Supported | Rejected | Rejected |
| function.json_quote | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.json_remove | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.json_replace | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.json_scalar | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.json_schema_valid | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.json_schema_validation_report | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.json_search | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.json_serialize | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.json_storage_free | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.json_storage_size | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.json_strip_nulls | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.json_to_tsvector | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.json_type | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.json_typeof | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.json_unquote | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.json_valid | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.json_value | Rejected | Rejected | Rejected | Supported | Rejected | Rejected |
| function.jsonb | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.jsonb_agg | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.jsonb_agg_strict | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.jsonb_array | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.jsonb_array_length | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.jsonb_build_array | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.jsonb_build_object | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.jsonb_extract | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.jsonb_extract_path | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.jsonb_extract_path_text | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.jsonb_group_array | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.jsonb_group_object | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.jsonb_insert | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.jsonb_object | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.jsonb_object_agg | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.jsonb_object_agg_strict | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.jsonb_object_agg_unique | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.jsonb_object_agg_unique_strict | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.jsonb_patch | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.jsonb_path_exists | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.jsonb_path_exists_opr | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.jsonb_path_exists_tz | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.jsonb_path_match | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.jsonb_path_match_opr | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.jsonb_path_match_tz | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.jsonb_path_query_array | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.jsonb_path_query_array_tz | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.jsonb_path_query_first | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.jsonb_path_query_first_tz | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.jsonb_pretty | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.jsonb_remove | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.jsonb_replace | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.jsonb_set | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.jsonb_set_lax | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.jsonb_strip_nulls | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.jsonb_to_tsvector | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.jsonb_typeof | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.julianday | Supported | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.justify_days | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.justify_hours | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.justify_interval | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.kurtosis_pop | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.kurtosis_samp | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.l1_distance | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.l2_distance | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.lag | Supported | Supported | Supported | Supported | Supported | Supported |
| function.lag.negative_offset | Supported | Supported | Rejected | Rejected | Supported | Supported |
| function.last_day | Rejected | Rejected | Supported | Rejected | Supported | Supported |
| function.last_insert_id | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.last_insert_rowid | Supported | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.last_value | Supported | Supported | Supported | Supported | Supported | Supported |
| function.lcase | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.lcm | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.lead | Supported | Supported | Supported | Supported | Supported | Supported |
| function.lead.negative_offset | Supported | Supported | Rejected | Rejected | Supported | Supported |
| function.least | Rejected | Supported | Supported | Rejected | Supported | Rejected |
| function.left | Rejected | Supported | Supported | Supported | Rejected | Supported |
| function.left_shift | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.length | - | - | Supported | - | - | - |
| function.length2 | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.length4 | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.lengthb | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.lengthc | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.like | Supported | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.like_escape | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.likely | Supported | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.line | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.ln | Rejected | Supported | Supported | Rejected | Supported | Supported |
| function.lnnvl | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.log | Rejected | Supported | Supported | Supported | Supported | Supported |
| function.log10 | Rejected | Supported | Supported | Supported | Rejected | Supported |
| function.log2 | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.lower | Supported | Supported | Supported | Supported | Supported | Supported |
| function.lower_inc | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.lower_inf | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.lpad | Rejected | Supported | Supported | Rejected | Supported | Supported |
| function.lseg | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.ltrim | Supported | Supported | Supported | Supported | Supported | Translated |
| function.macaddr | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.macaddr8 | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.macaddr8_set7bit | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.make_date | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.make_dbkey | Rejected | Rejected | Rejected | Rejected | Rejected | Supported |
| function.make_interval | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.make_set | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.make_time | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.make_timestamp | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.make_timestamptz | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.makedate | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.maketime | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.masklen | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.max | Supported | Supported | Supported | Supported | Supported | Supported |
| function.maxvalue | Rejected | Rejected | Rejected | Rejected | Rejected | Supported |
| function.mbrcontains | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.mbrcoveredby | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.mbrcovers | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.mbrdisjoint | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.mbrequals | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.mbrintersects | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.mbroverlaps | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.mbrtouches | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.mbrwithin | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.md5 | Rejected | Supported | Supported | Rejected | Rejected | Rejected |
| function.median | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.mid | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.min | Supported | Supported | Supported | Supported | Supported | Supported |
| function.min_scale | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.minvalue | Rejected | Rejected | Rejected | Rejected | Rejected | Supported |
| function.mod | Rejected | Supported | Supported | Rejected | Supported | Supported |
| function.money | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.monthname | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.months_between | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.multirange | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.name | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.name_const | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.nanvl | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.nchar | Rejected | Rejected | Rejected | Supported | Rejected | Rejected |
| function.nchr | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.netmask | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.network | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.network_larger | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.network_smaller | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.new_time | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.next_day | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.nls_charset_decl_len | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.nls_charset_id | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.nls_charset_name | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.nls_collation_id | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.nls_collation_name | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.nls_initcap | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.nls_lower | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.nls_upper | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.nlssort | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.normalize | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.normalize_decfloat | Rejected | Rejected | Rejected | Rejected | Rejected | Supported |
| function.notlike | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.npoints | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.nth_value | Supported | Supported | Supported | Rejected | Supported | Supported |
| function.ntile | Supported | Supported | Supported | Supported | Supported | Supported |
| function.nullif | Supported | Supported | Supported | Supported | Supported | Supported |
| function.num_nonnulls | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.num_nulls | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.numeric | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.numeric_div_trunc | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.numeric_exp | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.numeric_inc | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.numeric_larger | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.numeric_ln | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.numeric_log | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.numeric_smaller | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.numeric_sqrt | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.nummultirange | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.numnode | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.numrange | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.numrange_subdiff | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.numtodsinterval | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.numtoyminterval | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.nvl2 | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.obj_description | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.oct | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.octet_length | Rejected | Supported | Supported | Rejected | Rejected | Supported |
| function.oid | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.oidlarger | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.oidsmaller | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.ora_hash | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.oracle_sysdate | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.ord | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.overlaps | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.overlay | Rejected | Supported | Rejected | Rejected | Rejected | Supported |
| function.parse_ident | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.path | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.patindex | Rejected | Rejected | Rejected | Supported | Rejected | Rejected |
| function.pclose | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.percent_rank | Supported | Supported | Supported | Supported | Supported | Supported |
| function.period_add | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.period_diff | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.pg_backend_pid | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_basetype | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_blocking_pids | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_char_to_encoding | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_client_encoding | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_collation_actual_version | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_collation_for | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_collation_is_visible | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_column_compression | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_column_is_updatable | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_column_size | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_column_toast_chunk_id | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_conf_load_time | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_conversion_is_visible | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_current_snapshot | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_current_wal_flush_lsn | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_current_wal_insert_lsn | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_current_wal_lsn | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_database_collation_actual_version | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_database_size | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_describe_object | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_encoding_max_length | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_encoding_to_char | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_function_is_visible | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_get_function_arg_default | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_get_function_arguments | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_get_function_identity_arguments | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_get_function_result | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_get_function_sqlbody | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_get_functiondef | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_get_partition_constraintdef | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_get_partkeydef | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_get_replica_identity_index | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_get_serial_sequence | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_get_statisticsobjdef | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_get_statisticsobjdef_columns | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_get_statisticsobjdef_expressions | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_get_userbyid | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_has_role | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_index_column_has_property | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_index_has_property | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_indexam_has_property | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_indexes_size | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_input_error_info | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_input_is_valid | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_is_in_recovery | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_is_other_temp_schema | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_jit_available | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_last_wal_receive_lsn | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_last_wal_replay_lsn | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_last_xact_replay_timestamp | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_lsn | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_lsn_larger | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_lsn_smaller | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_my_temp_schema | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_notification_queue_usage | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_opclass_is_visible | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_operator_is_visible | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_opfamily_is_visible | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_partition_root | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_postmaster_start_time | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_relation_filenode | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_relation_filepath | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_relation_is_publishable | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_relation_is_updatable | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_relation_size | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_safe_snapshot_blocking_pids | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_settings_get_flags | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_size_bytes | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_size_pretty | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_snapshot_xmax | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_snapshot_xmin | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_analyze_count | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_autoanalyze_count | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_autovacuum_count | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_backend_activity_start | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_backend_client_port | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_backend_dbid | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_backend_pid | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_backend_start | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_backend_userid | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_backend_wait_event | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_backend_wait_event_type | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_backend_xact_start | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_bgwriter_buf_written_clean | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_bgwriter_maxwritten_clean | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_blocks_fetched | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_blocks_hit | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_buf_alloc | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_checkpointer_buffers_written | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_checkpointer_num_requested | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_checkpointer_num_timed | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_checkpointer_restartpoints_performed | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_checkpointer_restartpoints_requested | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_checkpointer_restartpoints_timed | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_checkpointer_sync_time | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_checkpointer_write_time | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_db_active_time | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_db_blk_read_time | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_db_blk_write_time | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_db_blocks_fetched | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_db_blocks_hit | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_db_checksum_failures | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_db_checksum_last_failure | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_db_conflict_all | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_db_conflict_bufferpin | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_db_conflict_lock | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_db_conflict_logicalslot | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_db_conflict_snapshot | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_db_conflict_startup_deadlock | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_db_conflict_tablespace | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_db_deadlocks | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_db_idle_in_transaction_time | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_db_numbackends | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_db_session_time | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_db_sessions | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_db_sessions_abandoned | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_db_sessions_fatal | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_db_sessions_killed | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_db_stat_reset_time | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_db_temp_bytes | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_db_temp_files | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_db_tuples_deleted | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_db_tuples_fetched | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_db_tuples_inserted | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_db_tuples_returned | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_db_tuples_updated | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_db_xact_commit | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_db_xact_rollback | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_dead_tuples | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_function_calls | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_function_self_time | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_function_total_time | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_ins_since_vacuum | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_last_analyze_time | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_last_autoanalyze_time | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_last_autovacuum_time | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_last_vacuum_time | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_lastscan | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_live_tuples | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_mod_since_analyze | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_numscans | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_snapshot_timestamp | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_tuples_deleted | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_tuples_fetched | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_tuples_hot_updated | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_tuples_inserted | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_tuples_newpage_updated | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_tuples_returned | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_tuples_updated | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_vacuum_count | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_xact_blocks_fetched | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_xact_blocks_hit | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_xact_function_calls | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_xact_function_self_time | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_xact_function_total_time | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_xact_numscans | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_xact_tuples_deleted | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_xact_tuples_fetched | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_xact_tuples_hot_updated | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_xact_tuples_inserted | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_xact_tuples_newpage_updated | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_xact_tuples_returned | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_stat_get_xact_tuples_updated | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_statistics_obj_is_visible | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_table_is_visible | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_table_size | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_tablespace_size | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_total_relation_size | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_trigger_depth | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_ts_config_is_visible | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_ts_dict_is_visible | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_ts_parser_is_visible | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_ts_template_is_visible | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_type_is_visible | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_typeof | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_visible_in_snapshot | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.pg_wal_lsn_diff | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pg_walfile_name | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.phraseto_tsquery | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.pi | Rejected | Supported | Supported | Supported | Rejected | Supported |
| function.plainto_tsquery | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.point | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.polygon | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.popen | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.position | Rejected | Supported | Supported | Rejected | Rejected | Supported |
| function.pow | Rejected | Supported | Supported | Rejected | Rejected | Rejected |
| function.power | Rejected | Supported | Supported | Supported | Supported | Supported |
| function.printf | Supported | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.ps_current_thread_id | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.ps_thread_id | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.qualified | Rejected | Supported | Supported | Supported | Supported | Supported |
| function.quantize | Rejected | Rejected | Rejected | Rejected | Rejected | Supported |
| function.querytree | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.quote | Supported | Rejected | Supported | Rejected | Rejected | Rejected |
| function.quote_ident | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.quote_literal | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.quote_nullable | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.quoted_identifier | Supported | Supported | Supported | Supported | Supported | Supported |
| function.quotename | Rejected | Rejected | Rejected | Supported | Rejected | Rejected |
| function.radians | Rejected | Supported | Supported | Supported | Rejected | Rejected |
| function.radius | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.rand | - | - | Supported | - | - | Supported |
| function.random | Supported | Supported | - | - | - | - |
| function.random_bytes | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.randomblob | Supported | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.range_agg | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.range_intersect_agg | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.range_merge | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.rank | Supported | Supported | Supported | Supported | Supported | Supported |
| function.raw_to_uuid | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.rawtohex | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.rawtonhex | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.rdb$role_in_use | Rejected | Rejected | Rejected | Rejected | Rejected | Supported |
| function.regexp_count | Rejected | Supported | Rejected | Rejected | Supported | Rejected |
| function.regexp_instr | Rejected | Supported | Supported | Rejected | Supported | Rejected |
| function.regexp_match | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.regexp_replace | Rejected | Supported | Supported | Rejected | Supported | Rejected |
| function.regexp_split_to_array | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.regexp_substr | Rejected | Supported | Supported | Rejected | Supported | Rejected |
| function.regr_avgx | Rejected | Supported | Rejected | Rejected | Supported | Supported |
| function.regr_avgy | Rejected | Supported | Rejected | Rejected | Supported | Supported |
| function.regr_count | Rejected | Supported | Rejected | Rejected | Supported | Supported |
| function.regr_intercept | Rejected | Supported | Rejected | Rejected | Supported | Supported |
| function.regr_r2 | Rejected | Supported | Rejected | Rejected | Supported | Supported |
| function.regr_slope | Rejected | Supported | Rejected | Rejected | Supported | Supported |
| function.regr_sxx | Rejected | Supported | Rejected | Rejected | Supported | Supported |
| function.regr_sxy | Rejected | Supported | Rejected | Rejected | Supported | Supported |
| function.regr_syy | Rejected | Supported | Rejected | Rejected | Supported | Supported |
| function.remainder | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.replace | Supported | Supported | Supported | Supported | Supported | Supported |
| function.reverse | Rejected | Supported | Supported | Supported | Supported | Supported |
| function.right | Rejected | Supported | Supported | Supported | Rejected | Supported |
| function.right_shift | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.roles_graphml | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.round | Supported | Supported | Supported | Supported | Supported | Supported |
| function.round.one_argument | Supported | Supported | Supported | Translated | Supported | Supported |
| function.round_ties_to_even | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.row_number | Supported | Supported | Supported | Supported | Supported | Supported |
| function.row_security_active | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.rowidtochar | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.rowidtonchar | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.rpad | Rejected | Supported | Supported | Rejected | Supported | Supported |
| function.rtrim | Supported | Supported | Supported | Supported | Supported | Translated |
| function.scale | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.sec_to_time | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.session_user | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.set_bit | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.set_byte | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.set_masklen | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.setweight | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.sha | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.sha1 | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.sha2 | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.sha224 | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.sha256 | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.sha384 | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.sha512 | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.shobj_description | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.sign | Rejected | Supported | Supported | Supported | Supported | Supported |
| function.similar_to_escape | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.sin | Rejected | Supported | Supported | Supported | Supported | Supported |
| function.sind | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.sinh | Rejected | Supported | Rejected | Rejected | Supported | Supported |
| function.skewness_pop | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.skewness_samp | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.slope | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.soundex | Rejected | Rejected | Supported | Supported | Supported | Rejected |
| function.space | Rejected | Rejected | Supported | Supported | Rejected | Rejected |
| function.split_part | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.sqlite_compileoption_get | Supported | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.sqlite_compileoption_used | Supported | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.sqlite_source_id | Supported | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.sqlite_version | Supported | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.sqrt | Rejected | Supported | Supported | Supported | Supported | Supported |
| function.square | Rejected | Rejected | Rejected | Supported | Rejected | Rejected |
| function.st_area | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_asbinary | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_asgeojson | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_astext | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_aswkb | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_aswkt | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_buffer | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_buffer_strategy | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_centroid | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_collect | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_contains | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_convexhull | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_crosses | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_difference | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_dimension | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_disjoint | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_distance | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_distance_sphere | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_endpoint | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_envelope | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_equals | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_exteriorring | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_frechetdistance | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_geohash | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_geomcollfromtext | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_geomcollfromtxt | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_geomcollfromwkb | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_geometrycollectionfromtext | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_geometrycollectionfromwkb | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_geometryfromtext | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_geometryfromwkb | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_geometryn | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_geometrytype | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_geomfromgeojson | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_geomfromtext | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_geomfromwkb | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_hausdorffdistance | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_interiorringn | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_intersection | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_intersects | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_isclosed | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_isempty | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_issimple | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_isvalid | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_latfromgeohash | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_latitude | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_length | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_linefromtext | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_linefromwkb | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_lineinterpolatepoint | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_lineinterpolatepoints | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_linestringfromtext | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_linestringfromwkb | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_longfromgeohash | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_longitude | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_makeenvelope | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_mlinefromtext | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_mlinefromwkb | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_mpointfromtext | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_mpointfromwkb | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_mpolyfromtext | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_mpolyfromwkb | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_multilinestringfromtext | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_multilinestringfromwkb | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_multipointfromtext | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_multipointfromwkb | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_multipolygonfromtext | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_multipolygonfromwkb | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_numgeometries | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_numinteriorring | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_numinteriorrings | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_numpoints | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_overlaps | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_pointatdistance | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_pointfromgeohash | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_pointfromtext | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_pointfromwkb | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_pointn | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_polyfromtext | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_polyfromwkb | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_polygonfromtext | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_polygonfromwkb | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_simplify | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_srid | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_startpoint | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_swapxy | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_symdifference | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_touches | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_transform | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_union | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_validate | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_within | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_x | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.st_y | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.standard_hash | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.starts_with | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.statement_digest | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.statement_digest_text | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.statement_timestamp | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.stats_mode | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.std | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.stddev | Rejected | Supported | Supported | Rejected | Supported | Rejected |
| function.stddev_pop | Rejected | Supported | Supported | Rejected | Supported | Supported |
| function.stddev_samp | Rejected | Supported | Supported | Rejected | Supported | Supported |
| function.stdev | Rejected | Rejected | Rejected | Supported | Rejected | Rejected |
| function.stdevp | Rejected | Rejected | Rejected | Supported | Rejected | Rejected |
| function.str_to_date | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.strcmp | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.strftime | Supported | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.string_agg | Rejected | - | - | - | - | - |
| function.string_escape | Rejected | Rejected | Rejected | Supported | Rejected | Rejected |
| function.string_to_array | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.strip | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.stuff | Rejected | Rejected | Rejected | Supported | Rejected | Rejected |
| function.subdate | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.substr | Supported | Supported | Supported | Rejected | Supported | Rejected |
| function.substr2 | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.substr4 | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.substrb | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.substrc | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.substring | Supported | Supported | Supported | Supported | Rejected | Supported |
| function.substring_index | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.subtime | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.subtype | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.sum | Supported | Supported | Supported | Supported | Supported | Supported |
| function.sys_context | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.sys_extract_utc | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.sys_guid | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.sysdate | - | - | Supported | - | - | - |
| function.system_user | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.tan | Rejected | Supported | Supported | Supported | Supported | Supported |
| function.tand | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.tanh | Rejected | Supported | Rejected | Rejected | Supported | Supported |
| function.text | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.text_larger | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.text_smaller | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.textlen | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.time | Supported | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.time_format | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.time_larger | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.time_smaller | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.time_to_sec | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.timediff | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.timeofday | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.timestamp | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.timestamp_larger | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.timestamp_smaller | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.timestamptz | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.timestamptz_larger | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.timestamptz_smaller | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.timetz_larger | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.timetz_smaller | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.timezone | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.to_ascii | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.to_base64 | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.to_bin | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.to_binary_double | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.to_binary_float | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.to_blob | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.to_boolean | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.to_char | Rejected | Supported | Rejected | Rejected | Supported | Rejected |
| function.to_clob | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.to_days | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.to_dsinterval | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.to_hex | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.to_json | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.to_jsonb | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.to_multi_byte | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.to_nchar | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.to_nclob | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.to_number | Rejected | Supported | Rejected | Rejected | Supported | Rejected |
| function.to_oct | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.to_regclass | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.to_regcollation | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.to_regnamespace | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.to_regoper | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.to_regoperator | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.to_regproc | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.to_regprocedure | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.to_regrole | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.to_regtype | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.to_regtypemod | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.to_seconds | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.to_single_byte | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.to_timestamp | Rejected | Supported | Rejected | Rejected | Supported | Rejected |
| function.to_timestamp_tz | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.to_tsquery | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.to_tsvector | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.to_utc_timestamp_tz | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.to_yminterval | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.total | Supported | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.total_changes | Supported | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.totalorder | Rejected | Rejected | Rejected | Rejected | Rejected | Supported |
| function.transaction_timestamp | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.translate | Rejected | Supported | Rejected | Supported | Supported | Rejected |
| function.trim | Supported | Supported | Supported | Supported | Supported | Supported |
| function.trim_array | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.trim_scale | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.trunc | Rejected | Supported | Rejected | Rejected | Supported | Supported |
| function.ts_delete | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.ts_headline | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.ts_rank | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.ts_rank_cd | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.tsmultirange | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.tsquery_phrase | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.tsrange | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.tsrange_subdiff | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.tstzmultirange | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.tstzrange | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.tstzrange_subdiff | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.tsvector_to_array | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.txid_current_snapshot | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.txid_snapshot_xmax | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.txid_snapshot_xmin | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.txid_visible_in_snapshot | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.typeof | Supported | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.tz_offset | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.ucase | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.uncompress | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.uncompressed_length | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.unhex | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.unicode | Supported | Rejected | Rejected | Supported | Rejected | Rejected |
| function.unicode_assigned | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.unicode_char | Rejected | Rejected | Rejected | Rejected | Rejected | Supported |
| function.unicode_val | Rejected | Rejected | Rejected | Rejected | Rejected | Supported |
| function.unicode_version | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.unistr | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.unistr_quote | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.unix_timestamp | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.unixepoch | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.unlikely | Supported | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.updatexml | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.upper | Supported | Supported | Supported | Supported | Supported | Supported |
| function.upper_inc | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.upper_inf | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.userenv | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.uuid | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.uuid_extract_timestamp | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.uuid_extract_version | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.uuid_short | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.uuid_to_bin | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.uuid_to_char | Rejected | Rejected | Rejected | Rejected | Rejected | Supported |
| function.uuid_to_raw | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.validate_password_strength | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.var | Rejected | Rejected | Rejected | Supported | Rejected | Rejected |
| function.var_pop | Rejected | Supported | Supported | Rejected | Supported | Supported |
| function.var_samp | Rejected | Supported | Supported | Rejected | Supported | Supported |
| function.variance | Rejected | Supported | Supported | Rejected | Supported | Rejected |
| function.varp | Rejected | Rejected | Rejected | Supported | Rejected | Rejected |
| function.vector | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.vector_dimension_count | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.vector_dimension_format | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.vector_distance | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.vector_norm | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.vector_serialize | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| function.version | Rejected | Supported | Supported | Rejected | Rejected | Rejected |
| function.vsize | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.websearch_to_tsquery | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.weekday | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.weekofyear | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.width | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.width_bucket | Rejected | Supported | Rejected | Rejected | Supported | Rejected |
| function.xid | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.xid8_larger | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.xid8_smaller | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.xml | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.xml_is_well_formed | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.xml_is_well_formed_content | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.xml_is_well_formed_document | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.xmlagg | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.xmlcdata | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.xmlcomment | Rejected | Supported | Rejected | Rejected | Supported | Rejected |
| function.xmlconcat | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| function.xmltext | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.xpath | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.xpath_exists | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| function.yearweek | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| function.zeroblob | Supported | Rejected | Rejected | Rejected | Rejected | Rejected |
| join.full | Rejected | Translated | Rejected | Translated | Translated | Translated |
| join.natural | Translated | Translated | Translated | Rejected | Translated | Rejected |
| join.right | Rejected | Translated | Translated | Translated | Translated | Translated |
| join.using | Translated | Translated | Translated | Rejected | Translated | Translated |
| json.extract | Translated | Translated | Translated | Rejected | Rejected | Rejected |
| json.operator.mysql_arrow | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| json.operator.mysql_unquoted_arrow | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| json.operator.postgres_arrow | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| json.path.array_index_extract | Translated | Translated | Translated | Rejected | Rejected | Rejected |
| json.path.simple | Translated | Translated | Translated | Translated | Translated | Translated |
| json.set | Translated | Translated | Translated | Translated | Rejected | Rejected |
| numeric.decimal_extended | Translated | Translated | Translated | Translated | Translated | Rejected |
| operator.ilike | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| operator.is_distinct_from | Supported | Supported | Translated | Rejected | Translated | Supported |
| ordering.nulls | Supported | Supported | Translated | Translated | Supported | Supported |
| ordering.ordinal | Translated | Translated | Translated | Translated | Translated | Translated |
| parameter.unbound | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| provider.source_profile | Supported | Supported | Supported | Supported | Supported | Supported |
| provider.target_profile | Supported | Supported | Supported | Supported | Supported | Supported |
| provider.unique_key_metadata | Supported | Supported | Supported | Supported | Supported | Supported |
| regex.match | Rejected | Translated | Translated | Rejected | Translated | Rejected |
| select.apply_join | Rejected | Rejected | Rejected | Supported | Rejected | Rejected |
| select.basic | Translated | Translated | Translated | Translated | Translated | Translated |
| select.cte_definition_local | Translated | Translated | Translated | Rejected | Rejected | Rejected |
| select.cte_derived | Translated | Translated | Translated | Rejected | Rejected | Rejected |
| select.cte_scalar_root | Translated | Translated | Translated | Rejected | Rejected | Rejected |
| select.cte_scope | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| select.cte_set | Translated | Translated | Translated | Translated | Translated | Translated |
| select.cte_set_branch | Translated | Translated | Translated | Rejected | Rejected | Rejected |
| select.distinct_on | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| select.fetch_percent | Rejected | Rejected | Rejected | Rejected | Supported | Rejected |
| select.fetch_with_ties | Rejected | Supported | Rejected | Rejected | Supported | Rejected |
| select.lateral_derived | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| select.pivot | Rejected | Rejected | Rejected | Supported | Supported | Rejected |
| select.recursive_cte | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| select.row_limit | Translated | Translated | Translated | Translated | Translated | Translated |
| select.singleton | Translated | Translated | Translated | Translated | Translated | Translated |
| select.tablesample | Rejected | Supported | Rejected | Supported | Supported | Rejected |
| select.unpivot | Rejected | Rejected | Rejected | Supported | Supported | Rejected |
| set.except_all | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| set.intersect_all | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| temporal.current_keywords | Supported | Supported | Supported | Supported | Translated | Supported |
| temporal.date_arithmetic | Translated | Translated | Translated | Translated | Translated | Translated |
| temporal.date_format | Translated | Translated | Translated | Translated | Translated | Rejected |
| temporal.date_only | Rejected | Rejected | Supported | Rejected | Rejected | Rejected |
| temporal.date_part.clock | Supported | Supported | Supported | Supported | Rejected | Supported |
| temporal.date_part.day_of_year | Supported | Supported | Supported | Supported | Supported | Supported |
| temporal.date_part.iso_week | Supported | Supported | Supported | Supported | Supported | Supported |
| temporal.date_part.iso_weekday | Supported | Supported | Supported | Supported | Supported | Supported |
| temporal.date_part.iso_year | Supported | Supported | Supported | Rejected | Supported | Rejected |
| temporal.date_part.postgres_extended | Rejected | Supported | Rejected | Rejected | Rejected | Rejected |
| temporal.date_part.quarter | Supported | Supported | Supported | Supported | Supported | Supported |
| temporal.date_part.sunday_zero_weekday | Supported | Supported | Supported | Supported | Supported | Supported |
| temporal.formatted_parse | Rejected | Translated | Translated | Rejected | Translated | Rejected |
| temporal.offset_timestamp | Translated | Translated | Rejected | Translated | Translated | Rejected |
| temporal.standalone_time | Translated | Translated | Translated | Translated | Rejected | Translated |
| temporal.typed_literals | Translated | Translated | Translated | Translated | Translated | Translated |
| transaction.savepoint | Supported | Supported | Supported | Supported | Supported | Supported |
| window.basic | Translated | Translated | Translated | Translated | Translated | Translated |
| window.exclude | Supported | Supported | Rejected | Rejected | Rejected | Rejected |
| window.frame | Translated | Translated | Translated | Translated | Translated | Translated |
| window.groups | Supported | Supported | Rejected | Rejected | Rejected | Rejected |
| window.null_treatment | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| window.null_treatment.first_last | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| window.null_treatment.ignore | Rejected | Rejected | Rejected | Rejected | Rejected | Rejected |
| window.range_offset | Supported | Supported | Supported | Rejected | Supported | Supported |

## Diagnostic IDs outside the matrix

Literal SQL capability messages in compiler source. These may describe alternate names, source syntax or statement constraints. Dynamically constructed IDs are outside this scan.

- `function.current_time` [ExpressionRules.fs L808](../src/HsSqlCore.Compiler/Capabilities/ExpressionRules.fs#L808)
- `function.date_format` [ExpressionRules.fs L684](../src/HsSqlCore.Compiler/Capabilities/ExpressionRules.fs#L684)
- `function.date_parse` [ExpressionRules.fs L688](../src/HsSqlCore.Compiler/Capabilities/ExpressionRules.fs#L688)
- `function.json_extract` [ExpressionRules.fs L765](../src/HsSqlCore.Compiler/Capabilities/ExpressionRules.fs#L765)
- `function.json_set` [ExpressionRules.fs L767](../src/HsSqlCore.Compiler/Capabilities/ExpressionRules.fs#L767)
- `function.regex_match` [ExpressionRules.fs L661](../src/HsSqlCore.Compiler/Capabilities/ExpressionRules.fs#L661), [ExpressionRules.fs L667](../src/HsSqlCore.Compiler/Capabilities/ExpressionRules.fs#L667), [ExpressionRules.fs L668](../src/HsSqlCore.Compiler/Capabilities/ExpressionRules.fs#L668)
- `json.path.property_chain` [Renderer.fs L1019](../src/HsSqlCore.Compiler/Rendering/Renderer.fs#L1019), [SemanticValidation.fs L136](../src/HsSqlCore.Compiler/Validation/SemanticValidation.fs#L136)
- `literal.time` [CapabilityContracts.fs L422](../src/HsSqlCore.Compiler/Contracts/CapabilityContracts.fs#L422)
- `mysql.with_delete` [CompilerDialect.fs L385](../src/HsSqlCore.Compiler/Capabilities/CompilerDialect.fs#L385), [AggregateValidation.fs L641](../src/HsSqlCore.Compiler/Validation/AggregateValidation.fs#L641)
- `mysql.with_delete.using` [AggregateValidation.fs L636](../src/HsSqlCore.Compiler/Validation/AggregateValidation.fs#L636)
- `mysql.with_update` [CompilerDialect.fs L367](../src/HsSqlCore.Compiler/Capabilities/CompilerDialect.fs#L367), [AggregateValidation.fs L568](../src/HsSqlCore.Compiler/Validation/AggregateValidation.fs#L568)
- `mysql.with_update.from` [AggregateValidation.fs L563](../src/HsSqlCore.Compiler/Validation/AggregateValidation.fs#L563)
- `numeric.exact_literal` [CapabilityValidation.fs L37](../src/HsSqlCore.Compiler/Capabilities/CapabilityValidation.fs#L37), [CapabilityValidation.fs L44](../src/HsSqlCore.Compiler/Capabilities/CapabilityValidation.fs#L44), [CapabilityValidation.fs L55](../src/HsSqlCore.Compiler/Capabilities/CapabilityValidation.fs#L55), [CapabilityValidation.fs L65](../src/HsSqlCore.Compiler/Capabilities/CapabilityValidation.fs#L65), [CapabilityValidation.fs L79](../src/HsSqlCore.Compiler/Capabilities/CapabilityValidation.fs#L79)
- `select.cte` [QueryRules.fs L106](../src/HsSqlCore.Compiler/Capabilities/QueryRules.fs#L106)
- `set.except_source` [QueryRules.fs L244](../src/HsSqlCore.Compiler/Capabilities/QueryRules.fs#L244), [QueryRules.fs L246](../src/HsSqlCore.Compiler/Capabilities/QueryRules.fs#L246), [QueryRules.fs L249](../src/HsSqlCore.Compiler/Capabilities/QueryRules.fs#L249)
- `sqlite.with_delete` [CompilerDialect.fs L394](../src/HsSqlCore.Compiler/Capabilities/CompilerDialect.fs#L394), [AggregateValidation.fs L650](../src/HsSqlCore.Compiler/Validation/AggregateValidation.fs#L650)
- `sqlite.with_update` [CompilerDialect.fs L376](../src/HsSqlCore.Compiler/Capabilities/CompilerDialect.fs#L376), [AggregateValidation.fs L582](../src/HsSqlCore.Compiler/Validation/AggregateValidation.fs#L582)
- `sqlite.with_update.from` [AggregateValidation.fs L577](../src/HsSqlCore.Compiler/Validation/AggregateValidation.fs#L577)
- `sqlserver.with_delete.from` [AggregateValidation.fs L623](../src/HsSqlCore.Compiler/Validation/AggregateValidation.fs#L623)
- `sqlserver.with_mutation_cte` [QueryRules.fs L80](../src/HsSqlCore.Compiler/Capabilities/QueryRules.fs#L80)
- `sqlserver.with_update.from` [AggregateValidation.fs L550](../src/HsSqlCore.Compiler/Validation/AggregateValidation.fs#L550)
- `temporal.date_part.isoyear` [ExpressionRules.fs L913](../src/HsSqlCore.Compiler/Capabilities/ExpressionRules.fs#L913), [ExpressionRules.fs L916](../src/HsSqlCore.Compiler/Capabilities/ExpressionRules.fs#L916)
- `temporal.firebird_time_zone_type` [ExpressionRules.fs L623](../src/HsSqlCore.Compiler/Capabilities/ExpressionRules.fs#L623), [ExpressionRules.fs L628](../src/HsSqlCore.Compiler/Capabilities/ExpressionRules.fs#L628)
- `window.groups.order_by` [SemanticValidation.fs L393](../src/HsSqlCore.Compiler/Validation/SemanticValidation.fs#L393)

## Firebird

- `aggregate.filtered_count` (Rejected) FILTER COUNT follows native expression.filter target capability and its provider/version proof.
- `aggregate.filtered_distinct_count` (Rejected) FILTER DISTINCT COUNT follows the native expression.filter capability and its explicit provider/version proof.
- `aggregate.string` (Translated) String aggregation lowers to provider-native syntax.
- `aggregate.string.dynamic_separator` (Rejected) Dynamic aggregate separators remain fail-closed.
- `aggregate.string.ordering` (Rejected) Firebird aggregate.string.ordering remains fail-closed.
- `ddl.truncate_table` (Rejected) Destructive same-provider TRUNCATE TABLE requires one qualified table and independent live validation.
- `dml.advanced` (Rejected) Portable column-only DML RETURNING is tracked separately by dml.returning_output, deterministic explicit-target INSERT conflict handling by dml.upsert_merge, and metadata-assured single-row SQL Server MERGE by dml.merge.single_row. general MERGE with multi-row/table/query sources, Oracle MERGE, cross-provider MERGE lowering, MySQL any-unique-key ON DUPLICATE KEY lowering without a sole-enforced-key equivalence proof, and conflict-update predicates/functions/subqueries remain outside the proven contract.
- `dml.basic` (Translated) INSERT VALUES, UPDATE, and DELETE use the structured DML path.
- `dml.conflict_do_nothing_any` (Rejected) Targetless ON CONFLICT DO NOTHING is available only for native PostgreSQL and version-proven SQLite; other providers remain fail-closed.
- `dml.delete.using` (Rejected) Joined DELETE remains fail-closed for this target provider until an equivalent target-row contract is proven.
- `dml.insert_implicit_columns` (Supported) INSERT INTO table VALUES (...) and INSERT INTO table SELECT ... without an explicit target-column list are preserved only for same-provider native compilation. Core validates uniform implicit VALUES row width but does not guess target-table column order or source/target width for implicit INSERT ... SELECT, leaving the native provider to validate its own schema contract. Cross-provider translation and conflict handling without explicit target columns remain fail-closed.
- `dml.insert_select` (Translated) INSERT SELECT is supported for statically-known source width.
- `dml.insert_select.cte_scope` (Translated) Statement-root CTE INSERT SELECT placement is provider-aware.
- `dml.merge.single_row` (Rejected) Canonical MERGE lowering is currently proven only for native SQL Server single-row USING (VALUES ...) statements; this provider remains fail-closed.
- `dml.nested_cte_scope` (Rejected) Nested DML CTE scope remains fail-closed.
- `dml.returning.expression` (Rejected) Firebird rich DSQL RETURNING requires an explicit target capability profile with ServerVersion 5.0 or newer.
- `dml.returning_output` (Rejected) Portable multi-row Firebird DSQL RETURNING remains fail-closed unless the target capability profile explicitly declares ServerVersion 5.0 or newer.
- `dml.target_alias` (Supported) Firebird UPDATE/DELETE target aliases are represented structurally and render with native AS alias syntax. Firebird requires the alias to replace the original target qualifier, matching the closed binder contract used for PostgreSQL; PostgreSQL and Firebird target aliases can therefore cross-lower within this proven intersection.
- `dml.update.boolean_assignment` (Translated) Boolean UPDATE assignment follows scalar-boolean capability.
- `dml.update.from` (Rejected) UPDATE ... FROM remains fail-closed for this target provider.
- `dml.update_expression` (Translated) UPDATE SET accepts structured scalar expressions.
- `dml.upsert_merge` (Rejected) Firebird raw UPDATE OR INSERT ... MATCHING is canonicalized only with an explicit MATCHING column list. Firebird target lowering is available only when DmlConflictTargetAssurance proves that the canonical conflict target equals the complete resolved primary key and the conflict update mirrors every supplied INSERT column as the same proposed-row column. Because this capability matrix has no per-statement primary-key assurance input, the default Firebird capability remains Rejected and fail-closed; DO NOTHING, partial updates, general UNIQUE-key matching, and general MERGE remain rejected.
- `expression.arithmetic` (Translated) Arithmetic operators are preserved structurally.
- `expression.boolean_literal_source` (Translated) Structured Core boolean values remain canonical. Raw SQL Server source rejects bare TRUE/FALSE before AST canonicalization because T-SQL bit constants use 0/1 and Core does not reinterpret those bare tokens as identifiers; quoted identifiers and numeric bit predicates remain available.
- `expression.boolean_select` (Supported) Boolean projection follows provider scalar-boolean capability.
- `expression.cast` (Translated) Standard CAST input is parsed into the closed algebraic SqlType model before normalization. Source spelling is retained for same-provider rendering. Cross-provider lowering uses typed semantics. Provider-native types carry explicit source-provider identity and fail closed at TargetCapability when no equivalent target type is proven. Raw PostgreSQL :: cast spelling remains source-dialect gated and is accepted only when the declared source dialect is PostgreSQL.
- `expression.concat` (Supported) The provider-native || operator is emitted.
- `expression.filter` (Rejected) Aggregate FILTER remains fail-closed unless the Firebird target capability profile explicitly declares ServerVersion 4.0 or newer.
- `expression.interval` (Rejected) PostgreSQL-style INTERVAL 'literal' has no declared target equivalent for this provider. Raw SQL that parses into this Core interval-literal shape is also rejected when the declared source dialect is non-PostgreSQL; provider-native interval forms such as MySQL INTERVAL expr unit require a separate structured translation contract.
- `expression.like_escape` (Translated) Explicit single-character literal LIKE ESCAPE is represented structurally and emitted for all target providers while the pattern remains parameterized. Dynamic, empty, multi-character, and control-character escape specifications fail-closed. MySQL NO_BACKSLASH_ESCAPES source requires the explicit escape contract for raw LIKE; target rendering does not rely on provider-default escape semantics.
- `expression.modulo` (Translated) MOD(left, right) lowering preserves modulo semantics.
- `expression.unary_numeric` (Translated) Unary numeric +expr and -expr are represented structurally for non-literal operands across all providers; signed numeric literals preserve their existing literal representation. Unary plus is normalized as an identity operation and unary minus is emitted natively.
- `function.abbrev` (Rejected) SQL capability 'function.abbrev' is unavailable for Firebird.
- `function.abs` (Supported) Core models ABS as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.acos` (Supported) Core models ACOS as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.acosd` (Rejected) SQL capability 'function.acosd' is unavailable for Firebird.
- `function.acosh` (Supported) Native-only ACOSH accepts 1 argument(s). Types and semantics follow the server.
- `function.add_months` (Rejected) SQL capability 'function.add_months' is unavailable for Firebird.
- `function.adddate` (Rejected) SQL capability 'function.adddate' is unavailable for Firebird.
- `function.addtime` (Rejected) SQL capability 'function.addtime' is unavailable for Firebird.
- `function.aes_decrypt` (Rejected) SQL capability 'function.aes_decrypt' is unavailable for Firebird.
- `function.aes_encrypt` (Rejected) SQL capability 'function.aes_encrypt' is unavailable for Firebird.
- `function.age` (Rejected) SQL capability 'function.age' is unavailable for Firebird.
- `function.any_value` (Rejected) SQL capability 'function.any_value' is unavailable for Firebird.
- `function.approx_count_distinct` (Rejected) SQL capability 'function.approx_count_distinct' is unavailable for Firebird.
- `function.approx_median` (Rejected) SQL capability 'function.approx_median' is unavailable for Firebird.
- `function.area` (Rejected) SQL capability 'function.area' is unavailable for Firebird.
- `function.array_agg` (Rejected) SQL capability 'function.array_agg' is unavailable for Firebird.
- `function.array_append` (Rejected) SQL capability 'function.array_append' is unavailable for Firebird.
- `function.array_cat` (Rejected) SQL capability 'function.array_cat' is unavailable for Firebird.
- `function.array_dims` (Rejected) SQL capability 'function.array_dims' is unavailable for Firebird.
- `function.array_fill` (Rejected) SQL capability 'function.array_fill' is unavailable for Firebird.
- `function.array_larger` (Rejected) SQL capability 'function.array_larger' is unavailable for Firebird.
- `function.array_length` (Rejected) SQL capability 'function.array_length' is unavailable for Firebird.
- `function.array_lower` (Rejected) SQL capability 'function.array_lower' is unavailable for Firebird.
- `function.array_ndims` (Rejected) SQL capability 'function.array_ndims' is unavailable for Firebird.
- `function.array_position` (Rejected) SQL capability 'function.array_position' is unavailable for Firebird.
- `function.array_positions` (Rejected) SQL capability 'function.array_positions' is unavailable for Firebird.
- `function.array_prepend` (Rejected) SQL capability 'function.array_prepend' is unavailable for Firebird.
- `function.array_remove` (Rejected) SQL capability 'function.array_remove' is unavailable for Firebird.
- `function.array_replace` (Rejected) SQL capability 'function.array_replace' is unavailable for Firebird.
- `function.array_sample` (Rejected) SQL capability 'function.array_sample' is unavailable for Firebird.
- `function.array_shuffle` (Rejected) SQL capability 'function.array_shuffle' is unavailable for Firebird.
- `function.array_smaller` (Rejected) SQL capability 'function.array_smaller' is unavailable for Firebird.
- `function.array_to_json` (Rejected) SQL capability 'function.array_to_json' is unavailable for Firebird.
- `function.array_to_string` (Rejected) SQL capability 'function.array_to_string' is unavailable for Firebird.
- `function.array_to_tsvector` (Rejected) SQL capability 'function.array_to_tsvector' is unavailable for Firebird.
- `function.array_upper` (Rejected) SQL capability 'function.array_upper' is unavailable for Firebird.
- `function.ascii` (Rejected) SQL capability 'function.ascii' is unavailable for Firebird.
- `function.ascii_char` (Supported) Native-only ASCII_CHAR accepts 1 argument(s). Types and semantics follow the server.
- `function.ascii_val` (Supported) Native-only ASCII_VAL accepts 1 argument(s). Types and semantics follow the server.
- `function.asciistr` (Rejected) SQL capability 'function.asciistr' is unavailable for Firebird.
- `function.asin` (Supported) Core models ASIN as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.asind` (Rejected) SQL capability 'function.asind' is unavailable for Firebird.
- `function.asinh` (Supported) Native-only ASINH accepts 1 argument(s). Types and semantics follow the server.
- `function.atan` (Supported) Core models ATAN as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.atan2` (Supported) Native-only ATAN2 accepts 2 argument(s). Types and semantics follow the server.
- `function.atan2d` (Rejected) SQL capability 'function.atan2d' is unavailable for Firebird.
- `function.atand` (Rejected) SQL capability 'function.atand' is unavailable for Firebird.
- `function.atanh` (Supported) Native-only ATANH accepts 1 argument(s). Types and semantics follow the server.
- `function.atn2` (Rejected) SQL capability 'function.atn2' is unavailable for Firebird.
- `function.avg` (Supported) Core models AVG as a Aggregate function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.base64_decode` (Supported) Native-only BASE64_DECODE accepts 1 argument(s). Types and semantics follow the server.
- `function.base64_encode` (Supported) Native-only BASE64_ENCODE accepts 1 argument(s). Types and semantics follow the server.
- `function.bin` (Rejected) SQL capability 'function.bin' is unavailable for Firebird.
- `function.bin_and` (Supported) Native-only BIN_AND accepts at least 2 argument(s). Types and semantics follow the server.
- `function.bin_not` (Supported) Native-only BIN_NOT accepts 1 argument(s). Types and semantics follow the server.
- `function.bin_or` (Supported) Native-only BIN_OR accepts at least 2 argument(s). Types and semantics follow the server.
- `function.bin_shl` (Supported) Native-only BIN_SHL accepts 2 argument(s). Types and semantics follow the server.
- `function.bin_shl_rot` (Supported) Native-only BIN_SHL_ROT accepts 2 argument(s). Types and semantics follow the server.
- `function.bin_shr` (Supported) Native-only BIN_SHR accepts 2 argument(s). Types and semantics follow the server.
- `function.bin_shr_rot` (Supported) Native-only BIN_SHR_ROT accepts 2 argument(s). Types and semantics follow the server.
- `function.bin_to_num` (Rejected) SQL capability 'function.bin_to_num' is unavailable for Firebird.
- `function.bin_to_uuid` (Rejected) SQL capability 'function.bin_to_uuid' is unavailable for Firebird.
- `function.bin_xor` (Supported) Native-only BIN_XOR accepts at least 2 argument(s). Types and semantics follow the server.
- `function.bit` (Rejected) SQL capability 'function.bit' is unavailable for Firebird.
- `function.bit_and` (Rejected) SQL capability 'function.bit_and' is unavailable for Firebird.
- `function.bit_and_agg` (Rejected) SQL capability 'function.bit_and_agg' is unavailable for Firebird.
- `function.bit_count` (Rejected) SQL capability 'function.bit_count' is unavailable for Firebird.
- `function.bit_length` (Supported) Native-only BIT_LENGTH accepts 1 argument(s). Types and semantics follow the server.
- `function.bit_or` (Rejected) SQL capability 'function.bit_or' is unavailable for Firebird.
- `function.bit_or_agg` (Rejected) SQL capability 'function.bit_or_agg' is unavailable for Firebird.
- `function.bit_xor` (Rejected) SQL capability 'function.bit_xor' is unavailable for Firebird.
- `function.bit_xor_agg` (Rejected) SQL capability 'function.bit_xor_agg' is unavailable for Firebird.
- `function.bitand` (Rejected) SQL capability 'function.bitand' is unavailable for Firebird.
- `function.bitmap_bit_position` (Rejected) SQL capability 'function.bitmap_bit_position' is unavailable for Firebird.
- `function.bitmap_bucket_number` (Rejected) SQL capability 'function.bitmap_bucket_number' is unavailable for Firebird.
- `function.bitor` (Rejected) SQL capability 'function.bitor' is unavailable for Firebird.
- `function.bitxor` (Rejected) SQL capability 'function.bitxor' is unavailable for Firebird.
- `function.blob_append` (Supported) Native-only BLOB_APPEND accepts at least 2 argument(s). Types and semantics follow the server.
- `function.bool` (Rejected) SQL capability 'function.bool' is unavailable for Firebird.
- `function.bool_and` (Rejected) SQL capability 'function.bool_and' is unavailable for Firebird.
- `function.bool_or` (Rejected) SQL capability 'function.bool_or' is unavailable for Firebird.
- `function.bound_box` (Rejected) SQL capability 'function.bound_box' is unavailable for Firebird.
- `function.box` (Rejected) SQL capability 'function.box' is unavailable for Firebird.
- `function.bpchar_larger` (Rejected) SQL capability 'function.bpchar_larger' is unavailable for Firebird.
- `function.bpchar_smaller` (Rejected) SQL capability 'function.bpchar_smaller' is unavailable for Firebird.
- `function.broadcast` (Rejected) SQL capability 'function.broadcast' is unavailable for Firebird.
- `function.btrim` (Rejected) SQL capability 'function.btrim' is unavailable for Firebird.
- `function.cardinality` (Rejected) SQL capability 'function.cardinality' is unavailable for Firebird.
- `function.cashlarger` (Rejected) SQL capability 'function.cashlarger' is unavailable for Firebird.
- `function.cashsmaller` (Rejected) SQL capability 'function.cashsmaller' is unavailable for Firebird.
- `function.cbrt` (Rejected) SQL capability 'function.cbrt' is unavailable for Firebird.
- `function.center` (Rejected) SQL capability 'function.center' is unavailable for Firebird.
- `function.changes` (Rejected) SQL capability 'function.changes' is unavailable for Firebird.
- `function.char` (Rejected) SQL capability 'function.char' is unavailable for Firebird.
- `function.char_to_uuid` (Supported) Native-only CHAR_TO_UUID accepts 1 argument(s). Types and semantics follow the server.
- `function.chartorowid` (Rejected) SQL capability 'function.chartorowid' is unavailable for Firebird.
- `function.chr` (Rejected) SQL capability 'function.chr' is unavailable for Firebird.
- `function.cidr` (Rejected) SQL capability 'function.cidr' is unavailable for Firebird.
- `function.circle` (Rejected) SQL capability 'function.circle' is unavailable for Firebird.
- `function.clock_timestamp` (Rejected) SQL capability 'function.clock_timestamp' is unavailable for Firebird.
- `function.coalesce` (Supported) Core models COALESCE with at least two arguments. Type coercion follows the target.
- `function.coercibility` (Rejected) SQL capability 'function.coercibility' is unavailable for Firebird.
- `function.col_description` (Rejected) SQL capability 'function.col_description' is unavailable for Firebird.
- `function.collation` (Rejected) SQL capability 'function.collation' is unavailable for Firebird.
- `function.compare_decfloat` (Supported) Native-only COMPARE_DECFLOAT accepts 2 argument(s). Types and semantics follow the server.
- `function.compose` (Rejected) SQL capability 'function.compose' is unavailable for Firebird.
- `function.compress` (Rejected) SQL capability 'function.compress' is unavailable for Firebird.
- `function.con_dbid_to_id` (Rejected) SQL capability 'function.con_dbid_to_id' is unavailable for Firebird.
- `function.con_guid_to_id` (Rejected) SQL capability 'function.con_guid_to_id' is unavailable for Firebird.
- `function.con_id_to_con_name` (Rejected) SQL capability 'function.con_id_to_con_name' is unavailable for Firebird.
- `function.con_id_to_dbid` (Rejected) SQL capability 'function.con_id_to_dbid' is unavailable for Firebird.
- `function.con_id_to_guid` (Rejected) SQL capability 'function.con_id_to_guid' is unavailable for Firebird.
- `function.con_id_to_uid` (Rejected) SQL capability 'function.con_id_to_uid' is unavailable for Firebird.
- `function.con_name_to_id` (Rejected) SQL capability 'function.con_name_to_id' is unavailable for Firebird.
- `function.con_uid_to_id` (Rejected) SQL capability 'function.con_uid_to_id' is unavailable for Firebird.
- `function.concat` (Rejected) SQL capability 'function.concat' is unavailable for Firebird.
- `function.concat_ws` (Rejected) SQL capability 'function.concat_ws' is unavailable for Firebird.
- `function.connection_id` (Rejected) SQL capability 'function.connection_id' is unavailable for Firebird.
- `function.conv` (Rejected) SQL capability 'function.conv' is unavailable for Firebird.
- `function.convert` (Rejected) SQL capability 'function.convert' is unavailable for Firebird.
- `function.convert_from` (Rejected) SQL capability 'function.convert_from' is unavailable for Firebird.
- `function.convert_to` (Rejected) SQL capability 'function.convert_to' is unavailable for Firebird.
- `function.convert_tz` (Rejected) SQL capability 'function.convert_tz' is unavailable for Firebird.
- `function.corr` (Supported) Native-only CORR accepts 2 expression(s) without DISTINCT, FILTER or OVER.
- `function.cos` (Supported) Core models COS as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.cosd` (Rejected) SQL capability 'function.cosd' is unavailable for Firebird.
- `function.cosh` (Supported) Native-only COSH accepts 1 argument(s). Types and semantics follow the server.
- `function.cosine_distance` (Rejected) SQL capability 'function.cosine_distance' is unavailable for Firebird.
- `function.cot` (Supported) Native-only COT accepts 1 argument(s). Types and semantics follow the server.
- `function.cotd` (Rejected) SQL capability 'function.cotd' is unavailable for Firebird.
- `function.count` (Supported) Core models COUNT as a Aggregate function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.covar_pop` (Supported) Native-only COVAR_POP accepts 2 expression(s) without DISTINCT, FILTER or OVER.
- `function.covar_samp` (Supported) Native-only COVAR_SAMP accepts 2 expression(s) without DISTINCT, FILTER or OVER.
- `function.crc32` (Rejected) SQL capability 'function.crc32' is unavailable for Firebird.
- `function.crypt_hash` (Supported) Native-only CRYPT_HASH accepts 2 argument(s). Types and semantics follow the server.
- `function.cume_dist` (Supported) Core models CUME_DIST as a Window function with 0 to 0 arguments. Argument, window and provider restrictions still apply.
- `function.curdate` (Rejected) SQL capability 'function.curdate' is unavailable for Firebird.
- `function.current_database` (Rejected) SQL capability 'function.current_database' is unavailable for Firebird.
- `function.current_role` (Rejected) SQL capability 'function.current_role' is unavailable for Firebird.
- `function.current_schema` (Rejected) SQL capability 'function.current_schema' is unavailable for Firebird.
- `function.current_schemas` (Rejected) SQL capability 'function.current_schemas' is unavailable for Firebird.
- `function.curtime` (Rejected) SQL capability 'function.curtime' is unavailable for Firebird.
- `function.datalength` (Rejected) SQL capability 'function.datalength' is unavailable for Firebird.
- `function.date_add` (Rejected) SQL capability 'function.date_add' is unavailable for Firebird.
- `function.date_bin` (Rejected) SQL capability 'function.date_bin' is unavailable for Firebird.
- `function.date_larger` (Rejected) SQL capability 'function.date_larger' is unavailable for Firebird.
- `function.date_smaller` (Rejected) SQL capability 'function.date_smaller' is unavailable for Firebird.
- `function.date_subtract` (Rejected) SQL capability 'function.date_subtract' is unavailable for Firebird.
- `function.date_trunc` (Rejected) SQL capability 'function.date_trunc' is unavailable for Firebird.
- `function.datemultirange` (Rejected) SQL capability 'function.datemultirange' is unavailable for Firebird.
- `function.daterange` (Rejected) SQL capability 'function.daterange' is unavailable for Firebird.
- `function.daterange_canonical` (Rejected) SQL capability 'function.daterange_canonical' is unavailable for Firebird.
- `function.daterange_subdiff` (Rejected) SQL capability 'function.daterange_subdiff' is unavailable for Firebird.
- `function.datetime` (Rejected) SQL capability 'function.datetime' is unavailable for Firebird.
- `function.dayname` (Rejected) SQL capability 'function.dayname' is unavailable for Firebird.
- `function.dayofmonth` (Rejected) SQL capability 'function.dayofmonth' is unavailable for Firebird.
- `function.dayofweek` (Rejected) SQL capability 'function.dayofweek' is unavailable for Firebird.
- `function.dayofyear` (Rejected) SQL capability 'function.dayofyear' is unavailable for Firebird.
- `function.decode` (Rejected) SQL capability 'function.decode' is unavailable for Firebird.
- `function.decompose` (Rejected) SQL capability 'function.decompose' is unavailable for Firebird.
- `function.degrees` (Rejected) SQL capability 'function.degrees' is unavailable for Firebird.
- `function.dense_rank` (Supported) Core models DENSE_RANK as a Window function with 0 to 0 arguments. Argument, window and provider restrictions still apply.
- `function.dexp` (Rejected) SQL capability 'function.dexp' is unavailable for Firebird.
- `function.diagonal` (Rejected) SQL capability 'function.diagonal' is unavailable for Firebird.
- `function.diameter` (Rejected) SQL capability 'function.diameter' is unavailable for Firebird.
- `function.difference` (Rejected) SQL capability 'function.difference' is unavailable for Firebird.
- `function.div` (Rejected) SQL capability 'function.div' is unavailable for Firebird.
- `function.dlog1` (Rejected) SQL capability 'function.dlog1' is unavailable for Firebird.
- `function.dlog10` (Rejected) SQL capability 'function.dlog10' is unavailable for Firebird.
- `function.dround` (Rejected) SQL capability 'function.dround' is unavailable for Firebird.
- `function.dtrunc` (Rejected) SQL capability 'function.dtrunc' is unavailable for Firebird.
- `function.dump` (Rejected) SQL capability 'function.dump' is unavailable for Firebird.
- `function.elt` (Rejected) SQL capability 'function.elt' is unavailable for Firebird.
- `function.empty_blob` (Rejected) SQL capability 'function.empty_blob' is unavailable for Firebird.
- `function.empty_clob` (Rejected) SQL capability 'function.empty_clob' is unavailable for Firebird.
- `function.encode` (Rejected) SQL capability 'function.encode' is unavailable for Firebird.
- `function.erf` (Rejected) SQL capability 'function.erf' is unavailable for Firebird.
- `function.erfc` (Rejected) SQL capability 'function.erfc' is unavailable for Firebird.
- `function.every` (Rejected) SQL capability 'function.every' is unavailable for Firebird.
- `function.exp` (Supported) Core models EXP as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.export_set` (Rejected) SQL capability 'function.export_set' is unavailable for Firebird.
- `function.extractvalue` (Rejected) SQL capability 'function.extractvalue' is unavailable for Firebird.
- `function.factorial` (Rejected) SQL capability 'function.factorial' is unavailable for Firebird.
- `function.family` (Rejected) SQL capability 'function.family' is unavailable for Firebird.
- `function.field` (Rejected) SQL capability 'function.field' is unavailable for Firebird.
- `function.find_in_set` (Rejected) SQL capability 'function.find_in_set' is unavailable for Firebird.
- `function.first_day` (Supported) Native-only FIRST_DAY accepts 2 argument(s). Types and semantics follow the server.
- `function.first_value` (Supported) Core models FIRST_VALUE as a Window function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.float4` (Rejected) SQL capability 'function.float4' is unavailable for Firebird.
- `function.float4larger` (Rejected) SQL capability 'function.float4larger' is unavailable for Firebird.
- `function.float4smaller` (Rejected) SQL capability 'function.float4smaller' is unavailable for Firebird.
- `function.float8` (Rejected) SQL capability 'function.float8' is unavailable for Firebird.
- `function.float8larger` (Rejected) SQL capability 'function.float8larger' is unavailable for Firebird.
- `function.float8smaller` (Rejected) SQL capability 'function.float8smaller' is unavailable for Firebird.
- `function.floor` (Supported) Core models FLOOR as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.format_bytes` (Rejected) SQL capability 'function.format_bytes' is unavailable for Firebird.
- `function.format_pico_time` (Rejected) SQL capability 'function.format_pico_time' is unavailable for Firebird.
- `function.format_type` (Rejected) SQL capability 'function.format_type' is unavailable for Firebird.
- `function.found_rows` (Rejected) SQL capability 'function.found_rows' is unavailable for Firebird.
- `function.from_base64` (Rejected) SQL capability 'function.from_base64' is unavailable for Firebird.
- `function.from_days` (Rejected) SQL capability 'function.from_days' is unavailable for Firebird.
- `function.from_tz` (Rejected) SQL capability 'function.from_tz' is unavailable for Firebird.
- `function.from_unixtime` (Rejected) SQL capability 'function.from_unixtime' is unavailable for Firebird.
- `function.gcd` (Rejected) SQL capability 'function.gcd' is unavailable for Firebird.
- `function.gen_random_uuid` (Rejected) SQL capability 'function.gen_random_uuid' is unavailable for Firebird.
- `function.gen_uuid` (Supported) Native-only GEN_UUID accepts 0 argument(s). Types and semantics follow the server.
- `function.get_bit` (Rejected) SQL capability 'function.get_bit' is unavailable for Firebird.
- `function.get_byte` (Rejected) SQL capability 'function.get_byte' is unavailable for Firebird.
- `function.get_current_ts_config` (Rejected) SQL capability 'function.get_current_ts_config' is unavailable for Firebird.
- `function.getdatabaseencoding` (Rejected) SQL capability 'function.getdatabaseencoding' is unavailable for Firebird.
- `function.glob` (Rejected) SQL capability 'function.glob' is unavailable for Firebird.
- `function.greatest` (Rejected) SQL capability 'function.greatest' is unavailable for Firebird.
- `function.group_id` (Rejected) SQL capability 'function.group_id' is unavailable for Firebird.
- `function.grouping` (Rejected) SQL capability 'function.grouping' is unavailable for Firebird.
- `function.grouping_id` (Rejected) SQL capability 'function.grouping_id' is unavailable for Firebird.
- `function.gtid_subset` (Rejected) SQL capability 'function.gtid_subset' is unavailable for Firebird.
- `function.gtid_subtract` (Rejected) SQL capability 'function.gtid_subtract' is unavailable for Firebird.
- `function.has_any_column_privilege` (Rejected) SQL capability 'function.has_any_column_privilege' is unavailable for Firebird.
- `function.has_column_privilege` (Rejected) SQL capability 'function.has_column_privilege' is unavailable for Firebird.
- `function.has_database_privilege` (Rejected) SQL capability 'function.has_database_privilege' is unavailable for Firebird.
- `function.has_foreign_data_wrapper_privilege` (Rejected) SQL capability 'function.has_foreign_data_wrapper_privilege' is unavailable for Firebird.
- `function.has_function_privilege` (Rejected) SQL capability 'function.has_function_privilege' is unavailable for Firebird.
- `function.has_language_privilege` (Rejected) SQL capability 'function.has_language_privilege' is unavailable for Firebird.
- `function.has_parameter_privilege` (Rejected) SQL capability 'function.has_parameter_privilege' is unavailable for Firebird.
- `function.has_schema_privilege` (Rejected) SQL capability 'function.has_schema_privilege' is unavailable for Firebird.
- `function.has_sequence_privilege` (Rejected) SQL capability 'function.has_sequence_privilege' is unavailable for Firebird.
- `function.has_server_privilege` (Rejected) SQL capability 'function.has_server_privilege' is unavailable for Firebird.
- `function.has_table_privilege` (Rejected) SQL capability 'function.has_table_privilege' is unavailable for Firebird.
- `function.has_tablespace_privilege` (Rejected) SQL capability 'function.has_tablespace_privilege' is unavailable for Firebird.
- `function.has_type_privilege` (Rejected) SQL capability 'function.has_type_privilege' is unavailable for Firebird.
- `function.hash` (Supported) Native-only HASH accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.height` (Rejected) SQL capability 'function.height' is unavailable for Firebird.
- `function.hex` (Rejected) SQL capability 'function.hex' is unavailable for Firebird.
- `function.hex_decode` (Supported) Native-only HEX_DECODE accepts 1 argument(s). Types and semantics follow the server.
- `function.hex_encode` (Supported) Native-only HEX_ENCODE accepts 1 argument(s). Types and semantics follow the server.
- `function.hextoraw` (Rejected) SQL capability 'function.hextoraw' is unavailable for Firebird.
- `function.host` (Rejected) SQL capability 'function.host' is unavailable for Firebird.
- `function.hostmask` (Rejected) SQL capability 'function.hostmask' is unavailable for Firebird.
- `function.icu_version` (Rejected) SQL capability 'function.icu_version' is unavailable for Firebird.
- `function.if` (Rejected) SQL capability 'function.if' is unavailable for Firebird.
- `function.iif` (Rejected) SQL capability 'function.iif' is unavailable for Firebird.
- `function.inet6_aton` (Rejected) SQL capability 'function.inet6_aton' is unavailable for Firebird.
- `function.inet6_ntoa` (Rejected) SQL capability 'function.inet6_ntoa' is unavailable for Firebird.
- `function.inet_aton` (Rejected) SQL capability 'function.inet_aton' is unavailable for Firebird.
- `function.inet_merge` (Rejected) SQL capability 'function.inet_merge' is unavailable for Firebird.
- `function.inet_ntoa` (Rejected) SQL capability 'function.inet_ntoa' is unavailable for Firebird.
- `function.inet_same_family` (Rejected) SQL capability 'function.inet_same_family' is unavailable for Firebird.
- `function.initcap` (Rejected) SQL capability 'function.initcap' is unavailable for Firebird.
- `function.inner_product` (Rejected) SQL capability 'function.inner_product' is unavailable for Firebird.
- `function.instr2` (Rejected) SQL capability 'function.instr2' is unavailable for Firebird.
- `function.instr4` (Rejected) SQL capability 'function.instr4' is unavailable for Firebird.
- `function.instrb` (Rejected) SQL capability 'function.instrb' is unavailable for Firebird.
- `function.instrc` (Rejected) SQL capability 'function.instrc' is unavailable for Firebird.
- `function.int2` (Rejected) SQL capability 'function.int2' is unavailable for Firebird.
- `function.int2larger` (Rejected) SQL capability 'function.int2larger' is unavailable for Firebird.
- `function.int2smaller` (Rejected) SQL capability 'function.int2smaller' is unavailable for Firebird.
- `function.int4` (Rejected) SQL capability 'function.int4' is unavailable for Firebird.
- `function.int4inc` (Rejected) SQL capability 'function.int4inc' is unavailable for Firebird.
- `function.int4larger` (Rejected) SQL capability 'function.int4larger' is unavailable for Firebird.
- `function.int4multirange` (Rejected) SQL capability 'function.int4multirange' is unavailable for Firebird.
- `function.int4range` (Rejected) SQL capability 'function.int4range' is unavailable for Firebird.
- `function.int4range_canonical` (Rejected) SQL capability 'function.int4range_canonical' is unavailable for Firebird.
- `function.int4range_subdiff` (Rejected) SQL capability 'function.int4range_subdiff' is unavailable for Firebird.
- `function.int4smaller` (Rejected) SQL capability 'function.int4smaller' is unavailable for Firebird.
- `function.int8` (Rejected) SQL capability 'function.int8' is unavailable for Firebird.
- `function.int8dec` (Rejected) SQL capability 'function.int8dec' is unavailable for Firebird.
- `function.int8inc` (Rejected) SQL capability 'function.int8inc' is unavailable for Firebird.
- `function.int8larger` (Rejected) SQL capability 'function.int8larger' is unavailable for Firebird.
- `function.int8multirange` (Rejected) SQL capability 'function.int8multirange' is unavailable for Firebird.
- `function.int8range` (Rejected) SQL capability 'function.int8range' is unavailable for Firebird.
- `function.int8range_canonical` (Rejected) SQL capability 'function.int8range_canonical' is unavailable for Firebird.
- `function.int8range_subdiff` (Rejected) SQL capability 'function.int8range_subdiff' is unavailable for Firebird.
- `function.int8smaller` (Rejected) SQL capability 'function.int8smaller' is unavailable for Firebird.
- `function.interval` (Rejected) SQL capability 'function.interval' is unavailable for Firebird.
- `function.interval_larger` (Rejected) SQL capability 'function.interval_larger' is unavailable for Firebird.
- `function.interval_smaller` (Rejected) SQL capability 'function.interval_smaller' is unavailable for Firebird.
- `function.is_free_lock` (Rejected) SQL capability 'function.is_free_lock' is unavailable for Firebird.
- `function.is_ipv4` (Rejected) SQL capability 'function.is_ipv4' is unavailable for Firebird.
- `function.is_ipv4_compat` (Rejected) SQL capability 'function.is_ipv4_compat' is unavailable for Firebird.
- `function.is_ipv4_mapped` (Rejected) SQL capability 'function.is_ipv4_mapped' is unavailable for Firebird.
- `function.is_ipv6` (Rejected) SQL capability 'function.is_ipv6' is unavailable for Firebird.
- `function.is_normalized` (Rejected) SQL capability 'function.is_normalized' is unavailable for Firebird.
- `function.is_used_lock` (Rejected) SQL capability 'function.is_used_lock' is unavailable for Firebird.
- `function.is_uuid` (Rejected) SQL capability 'function.is_uuid' is unavailable for Firebird.
- `function.isclosed` (Rejected) SQL capability 'function.isclosed' is unavailable for Firebird.
- `function.isdate` (Rejected) SQL capability 'function.isdate' is unavailable for Firebird.
- `function.isempty` (Rejected) SQL capability 'function.isempty' is unavailable for Firebird.
- `function.isfinite` (Rejected) SQL capability 'function.isfinite' is unavailable for Firebird.
- `function.ishorizontal` (Rejected) SQL capability 'function.ishorizontal' is unavailable for Firebird.
- `function.isjson` (Rejected) SQL capability 'function.isjson' is unavailable for Firebird.
- `function.isnull` (Rejected) SQL capability 'function.isnull' is unavailable for Firebird.
- `function.isnumeric` (Rejected) SQL capability 'function.isnumeric' is unavailable for Firebird.
- `function.isopen` (Rejected) SQL capability 'function.isopen' is unavailable for Firebird.
- `function.isparallel` (Rejected) SQL capability 'function.isparallel' is unavailable for Firebird.
- `function.isperp` (Rejected) SQL capability 'function.isperp' is unavailable for Firebird.
- `function.isvertical` (Rejected) SQL capability 'function.isvertical' is unavailable for Firebird.
- `function.json` (Rejected) SQL capability 'function.json' is unavailable for Firebird.
- `function.json_agg` (Rejected) SQL capability 'function.json_agg' is unavailable for Firebird.
- `function.json_agg_strict` (Rejected) SQL capability 'function.json_agg_strict' is unavailable for Firebird.
- `function.json_array` (Rejected) SQL capability 'function.json_array' is unavailable for Firebird.
- `function.json_array_append` (Rejected) SQL capability 'function.json_array_append' is unavailable for Firebird.
- `function.json_array_insert` (Rejected) SQL capability 'function.json_array_insert' is unavailable for Firebird.
- `function.json_array_length` (Rejected) SQL capability 'function.json_array_length' is unavailable for Firebird.
- `function.json_arrayagg` (Rejected) SQL capability 'function.json_arrayagg' is unavailable for Firebird.
- `function.json_build_array` (Rejected) SQL capability 'function.json_build_array' is unavailable for Firebird.
- `function.json_build_object` (Rejected) SQL capability 'function.json_build_object' is unavailable for Firebird.
- `function.json_contains` (Rejected) SQL capability 'function.json_contains' is unavailable for Firebird.
- `function.json_contains_path` (Rejected) SQL capability 'function.json_contains_path' is unavailable for Firebird.
- `function.json_depth` (Rejected) SQL capability 'function.json_depth' is unavailable for Firebird.
- `function.json_equal` (Rejected) SQL capability 'function.json_equal' is unavailable for Firebird.
- `function.json_error_position` (Rejected) SQL capability 'function.json_error_position' is unavailable for Firebird.
- `function.json_extract_path` (Rejected) SQL capability 'function.json_extract_path' is unavailable for Firebird.
- `function.json_extract_path_text` (Rejected) SQL capability 'function.json_extract_path_text' is unavailable for Firebird.
- `function.json_group_array` (Rejected) SQL capability 'function.json_group_array' is unavailable for Firebird.
- `function.json_group_object` (Rejected) SQL capability 'function.json_group_object' is unavailable for Firebird.
- `function.json_insert` (Rejected) SQL capability 'function.json_insert' is unavailable for Firebird.
- `function.json_keys` (Rejected) SQL capability 'function.json_keys' is unavailable for Firebird.
- `function.json_length` (Rejected) SQL capability 'function.json_length' is unavailable for Firebird.
- `function.json_merge` (Rejected) SQL capability 'function.json_merge' is unavailable for Firebird.
- `function.json_merge_patch` (Rejected) SQL capability 'function.json_merge_patch' is unavailable for Firebird.
- `function.json_merge_preserve` (Rejected) SQL capability 'function.json_merge_preserve' is unavailable for Firebird.
- `function.json_mergepatch` (Rejected) SQL capability 'function.json_mergepatch' is unavailable for Firebird.
- `function.json_modify` (Rejected) SQL capability 'function.json_modify' is unavailable for Firebird.
- `function.json_object` (Rejected) SQL capability 'function.json_object' is unavailable for Firebird.
- `function.json_object_agg` (Rejected) SQL capability 'function.json_object_agg' is unavailable for Firebird.
- `function.json_object_agg_strict` (Rejected) SQL capability 'function.json_object_agg_strict' is unavailable for Firebird.
- `function.json_object_agg_unique` (Rejected) SQL capability 'function.json_object_agg_unique' is unavailable for Firebird.
- `function.json_object_agg_unique_strict` (Rejected) SQL capability 'function.json_object_agg_unique_strict' is unavailable for Firebird.
- `function.json_objectagg` (Rejected) SQL capability 'function.json_objectagg' is unavailable for Firebird.
- `function.json_overlaps` (Rejected) SQL capability 'function.json_overlaps' is unavailable for Firebird.
- `function.json_patch` (Rejected) SQL capability 'function.json_patch' is unavailable for Firebird.
- `function.json_pretty` (Rejected) SQL capability 'function.json_pretty' is unavailable for Firebird.
- `function.json_query` (Rejected) SQL capability 'function.json_query' is unavailable for Firebird.
- `function.json_quote` (Rejected) SQL capability 'function.json_quote' is unavailable for Firebird.
- `function.json_remove` (Rejected) SQL capability 'function.json_remove' is unavailable for Firebird.
- `function.json_replace` (Rejected) SQL capability 'function.json_replace' is unavailable for Firebird.
- `function.json_scalar` (Rejected) SQL capability 'function.json_scalar' is unavailable for Firebird.
- `function.json_schema_valid` (Rejected) SQL capability 'function.json_schema_valid' is unavailable for Firebird.
- `function.json_schema_validation_report` (Rejected) SQL capability 'function.json_schema_validation_report' is unavailable for Firebird.
- `function.json_search` (Rejected) SQL capability 'function.json_search' is unavailable for Firebird.
- `function.json_serialize` (Rejected) SQL capability 'function.json_serialize' is unavailable for Firebird.
- `function.json_storage_free` (Rejected) SQL capability 'function.json_storage_free' is unavailable for Firebird.
- `function.json_storage_size` (Rejected) SQL capability 'function.json_storage_size' is unavailable for Firebird.
- `function.json_strip_nulls` (Rejected) SQL capability 'function.json_strip_nulls' is unavailable for Firebird.
- `function.json_to_tsvector` (Rejected) SQL capability 'function.json_to_tsvector' is unavailable for Firebird.
- `function.json_type` (Rejected) SQL capability 'function.json_type' is unavailable for Firebird.
- `function.json_typeof` (Rejected) SQL capability 'function.json_typeof' is unavailable for Firebird.
- `function.json_unquote` (Rejected) SQL capability 'function.json_unquote' is unavailable for Firebird.
- `function.json_valid` (Rejected) SQL capability 'function.json_valid' is unavailable for Firebird.
- `function.json_value` (Rejected) SQL capability 'function.json_value' is unavailable for Firebird.
- `function.jsonb` (Rejected) SQL capability 'function.jsonb' is unavailable for Firebird.
- `function.jsonb_agg` (Rejected) SQL capability 'function.jsonb_agg' is unavailable for Firebird.
- `function.jsonb_agg_strict` (Rejected) SQL capability 'function.jsonb_agg_strict' is unavailable for Firebird.
- `function.jsonb_array` (Rejected) SQL capability 'function.jsonb_array' is unavailable for Firebird.
- `function.jsonb_array_length` (Rejected) SQL capability 'function.jsonb_array_length' is unavailable for Firebird.
- `function.jsonb_build_array` (Rejected) SQL capability 'function.jsonb_build_array' is unavailable for Firebird.
- `function.jsonb_build_object` (Rejected) SQL capability 'function.jsonb_build_object' is unavailable for Firebird.
- `function.jsonb_extract` (Rejected) SQL capability 'function.jsonb_extract' is unavailable for Firebird.
- `function.jsonb_extract_path` (Rejected) SQL capability 'function.jsonb_extract_path' is unavailable for Firebird.
- `function.jsonb_extract_path_text` (Rejected) SQL capability 'function.jsonb_extract_path_text' is unavailable for Firebird.
- `function.jsonb_group_array` (Rejected) SQL capability 'function.jsonb_group_array' is unavailable for Firebird.
- `function.jsonb_group_object` (Rejected) SQL capability 'function.jsonb_group_object' is unavailable for Firebird.
- `function.jsonb_insert` (Rejected) SQL capability 'function.jsonb_insert' is unavailable for Firebird.
- `function.jsonb_object` (Rejected) SQL capability 'function.jsonb_object' is unavailable for Firebird.
- `function.jsonb_object_agg` (Rejected) SQL capability 'function.jsonb_object_agg' is unavailable for Firebird.
- `function.jsonb_object_agg_strict` (Rejected) SQL capability 'function.jsonb_object_agg_strict' is unavailable for Firebird.
- `function.jsonb_object_agg_unique` (Rejected) SQL capability 'function.jsonb_object_agg_unique' is unavailable for Firebird.
- `function.jsonb_object_agg_unique_strict` (Rejected) SQL capability 'function.jsonb_object_agg_unique_strict' is unavailable for Firebird.
- `function.jsonb_patch` (Rejected) SQL capability 'function.jsonb_patch' is unavailable for Firebird.
- `function.jsonb_path_exists` (Rejected) SQL capability 'function.jsonb_path_exists' is unavailable for Firebird.
- `function.jsonb_path_exists_opr` (Rejected) SQL capability 'function.jsonb_path_exists_opr' is unavailable for Firebird.
- `function.jsonb_path_exists_tz` (Rejected) SQL capability 'function.jsonb_path_exists_tz' is unavailable for Firebird.
- `function.jsonb_path_match` (Rejected) SQL capability 'function.jsonb_path_match' is unavailable for Firebird.
- `function.jsonb_path_match_opr` (Rejected) SQL capability 'function.jsonb_path_match_opr' is unavailable for Firebird.
- `function.jsonb_path_match_tz` (Rejected) SQL capability 'function.jsonb_path_match_tz' is unavailable for Firebird.
- `function.jsonb_path_query_array` (Rejected) SQL capability 'function.jsonb_path_query_array' is unavailable for Firebird.
- `function.jsonb_path_query_array_tz` (Rejected) SQL capability 'function.jsonb_path_query_array_tz' is unavailable for Firebird.
- `function.jsonb_path_query_first` (Rejected) SQL capability 'function.jsonb_path_query_first' is unavailable for Firebird.
- `function.jsonb_path_query_first_tz` (Rejected) SQL capability 'function.jsonb_path_query_first_tz' is unavailable for Firebird.
- `function.jsonb_pretty` (Rejected) SQL capability 'function.jsonb_pretty' is unavailable for Firebird.
- `function.jsonb_remove` (Rejected) SQL capability 'function.jsonb_remove' is unavailable for Firebird.
- `function.jsonb_replace` (Rejected) SQL capability 'function.jsonb_replace' is unavailable for Firebird.
- `function.jsonb_set` (Rejected) SQL capability 'function.jsonb_set' is unavailable for Firebird.
- `function.jsonb_set_lax` (Rejected) SQL capability 'function.jsonb_set_lax' is unavailable for Firebird.
- `function.jsonb_strip_nulls` (Rejected) SQL capability 'function.jsonb_strip_nulls' is unavailable for Firebird.
- `function.jsonb_to_tsvector` (Rejected) SQL capability 'function.jsonb_to_tsvector' is unavailable for Firebird.
- `function.jsonb_typeof` (Rejected) SQL capability 'function.jsonb_typeof' is unavailable for Firebird.
- `function.julianday` (Rejected) SQL capability 'function.julianday' is unavailable for Firebird.
- `function.justify_days` (Rejected) SQL capability 'function.justify_days' is unavailable for Firebird.
- `function.justify_hours` (Rejected) SQL capability 'function.justify_hours' is unavailable for Firebird.
- `function.justify_interval` (Rejected) SQL capability 'function.justify_interval' is unavailable for Firebird.
- `function.kurtosis_pop` (Rejected) SQL capability 'function.kurtosis_pop' is unavailable for Firebird.
- `function.kurtosis_samp` (Rejected) SQL capability 'function.kurtosis_samp' is unavailable for Firebird.
- `function.l1_distance` (Rejected) SQL capability 'function.l1_distance' is unavailable for Firebird.
- `function.l2_distance` (Rejected) SQL capability 'function.l2_distance' is unavailable for Firebird.
- `function.lag` (Supported) Core models LAG as a Window function with 1 to 3 arguments. Argument, window and provider restrictions still apply.
- `function.lag.negative_offset` (Supported) Core permits a negative literal offset for LAG. Server execution is not verified.
- `function.last_day` (Supported) Native-only LAST_DAY accepts 2 argument(s). Types and semantics follow the server.
- `function.last_insert_id` (Rejected) SQL capability 'function.last_insert_id' is unavailable for Firebird.
- `function.last_insert_rowid` (Rejected) SQL capability 'function.last_insert_rowid' is unavailable for Firebird.
- `function.last_value` (Supported) Core models LAST_VALUE as a Window function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.lcase` (Rejected) SQL capability 'function.lcase' is unavailable for Firebird.
- `function.lcm` (Rejected) SQL capability 'function.lcm' is unavailable for Firebird.
- `function.lead` (Supported) Core models LEAD as a Window function with 1 to 3 arguments. Argument, window and provider restrictions still apply.
- `function.lead.negative_offset` (Supported) Core permits a negative literal offset for LEAD. Server execution is not verified.
- `function.least` (Rejected) SQL capability 'function.least' is unavailable for Firebird.
- `function.left` (Supported) Native-only LEFT accepts 2 argument(s). Types and semantics follow the server.
- `function.left_shift` (Rejected) SQL capability 'function.left_shift' is unavailable for Firebird.
- `function.length2` (Rejected) SQL capability 'function.length2' is unavailable for Firebird.
- `function.length4` (Rejected) SQL capability 'function.length4' is unavailable for Firebird.
- `function.lengthb` (Rejected) SQL capability 'function.lengthb' is unavailable for Firebird.
- `function.lengthc` (Rejected) SQL capability 'function.lengthc' is unavailable for Firebird.
- `function.like` (Rejected) SQL capability 'function.like' is unavailable for Firebird.
- `function.like_escape` (Rejected) SQL capability 'function.like_escape' is unavailable for Firebird.
- `function.likely` (Rejected) SQL capability 'function.likely' is unavailable for Firebird.
- `function.line` (Rejected) SQL capability 'function.line' is unavailable for Firebird.
- `function.ln` (Supported) Native-only LN accepts 1 argument(s). Types and semantics follow the server.
- `function.lnnvl` (Rejected) SQL capability 'function.lnnvl' is unavailable for Firebird.
- `function.log` (Supported) Native-only LOG accepts 2 argument(s). Base and argument order follow the server.
- `function.log10` (Supported) Native-only LOG10 accepts 1 argument(s). Types and semantics follow the server.
- `function.log2` (Rejected) SQL capability 'function.log2' is unavailable for Firebird.
- `function.lower` (Supported) Core models LOWER as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.lower_inc` (Rejected) SQL capability 'function.lower_inc' is unavailable for Firebird.
- `function.lower_inf` (Rejected) SQL capability 'function.lower_inf' is unavailable for Firebird.
- `function.lpad` (Supported) Native-only LPAD accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.lseg` (Rejected) SQL capability 'function.lseg' is unavailable for Firebird.
- `function.ltrim` (Translated) Firebird uses TRIM with LEADING or TRAILING for a single unqualified argument.
- `function.macaddr` (Rejected) SQL capability 'function.macaddr' is unavailable for Firebird.
- `function.macaddr8` (Rejected) SQL capability 'function.macaddr8' is unavailable for Firebird.
- `function.macaddr8_set7bit` (Rejected) SQL capability 'function.macaddr8_set7bit' is unavailable for Firebird.
- `function.make_date` (Rejected) SQL capability 'function.make_date' is unavailable for Firebird.
- `function.make_dbkey` (Supported) Native-only MAKE_DBKEY accepts 2 to 4 argument(s). Types and semantics follow the server.
- `function.make_interval` (Rejected) SQL capability 'function.make_interval' is unavailable for Firebird.
- `function.make_set` (Rejected) SQL capability 'function.make_set' is unavailable for Firebird.
- `function.make_time` (Rejected) SQL capability 'function.make_time' is unavailable for Firebird.
- `function.make_timestamp` (Rejected) SQL capability 'function.make_timestamp' is unavailable for Firebird.
- `function.make_timestamptz` (Rejected) SQL capability 'function.make_timestamptz' is unavailable for Firebird.
- `function.makedate` (Rejected) SQL capability 'function.makedate' is unavailable for Firebird.
- `function.maketime` (Rejected) SQL capability 'function.maketime' is unavailable for Firebird.
- `function.masklen` (Rejected) SQL capability 'function.masklen' is unavailable for Firebird.
- `function.max` (Supported) Core models MAX as a Aggregate function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.maxvalue` (Supported) Native-only MAXVALUE accepts at least 1 argument(s). Types and semantics follow the server.
- `function.mbrcontains` (Rejected) SQL capability 'function.mbrcontains' is unavailable for Firebird.
- `function.mbrcoveredby` (Rejected) SQL capability 'function.mbrcoveredby' is unavailable for Firebird.
- `function.mbrcovers` (Rejected) SQL capability 'function.mbrcovers' is unavailable for Firebird.
- `function.mbrdisjoint` (Rejected) SQL capability 'function.mbrdisjoint' is unavailable for Firebird.
- `function.mbrequals` (Rejected) SQL capability 'function.mbrequals' is unavailable for Firebird.
- `function.mbrintersects` (Rejected) SQL capability 'function.mbrintersects' is unavailable for Firebird.
- `function.mbroverlaps` (Rejected) SQL capability 'function.mbroverlaps' is unavailable for Firebird.
- `function.mbrtouches` (Rejected) SQL capability 'function.mbrtouches' is unavailable for Firebird.
- `function.mbrwithin` (Rejected) SQL capability 'function.mbrwithin' is unavailable for Firebird.
- `function.md5` (Rejected) SQL capability 'function.md5' is unavailable for Firebird.
- `function.median` (Rejected) SQL capability 'function.median' is unavailable for Firebird.
- `function.mid` (Rejected) SQL capability 'function.mid' is unavailable for Firebird.
- `function.min` (Supported) Core models MIN as a Aggregate function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.min_scale` (Rejected) SQL capability 'function.min_scale' is unavailable for Firebird.
- `function.minvalue` (Supported) Native-only MINVALUE accepts at least 1 argument(s). Types and semantics follow the server.
- `function.mod` (Supported) Native-only MOD accepts 2 argument(s). Types and semantics follow the server.
- `function.money` (Rejected) SQL capability 'function.money' is unavailable for Firebird.
- `function.monthname` (Rejected) SQL capability 'function.monthname' is unavailable for Firebird.
- `function.months_between` (Rejected) SQL capability 'function.months_between' is unavailable for Firebird.
- `function.multirange` (Rejected) SQL capability 'function.multirange' is unavailable for Firebird.
- `function.name` (Rejected) SQL capability 'function.name' is unavailable for Firebird.
- `function.name_const` (Rejected) SQL capability 'function.name_const' is unavailable for Firebird.
- `function.nanvl` (Rejected) SQL capability 'function.nanvl' is unavailable for Firebird.
- `function.nchar` (Rejected) SQL capability 'function.nchar' is unavailable for Firebird.
- `function.nchr` (Rejected) SQL capability 'function.nchr' is unavailable for Firebird.
- `function.netmask` (Rejected) SQL capability 'function.netmask' is unavailable for Firebird.
- `function.network` (Rejected) SQL capability 'function.network' is unavailable for Firebird.
- `function.network_larger` (Rejected) SQL capability 'function.network_larger' is unavailable for Firebird.
- `function.network_smaller` (Rejected) SQL capability 'function.network_smaller' is unavailable for Firebird.
- `function.new_time` (Rejected) SQL capability 'function.new_time' is unavailable for Firebird.
- `function.next_day` (Rejected) SQL capability 'function.next_day' is unavailable for Firebird.
- `function.nls_charset_decl_len` (Rejected) SQL capability 'function.nls_charset_decl_len' is unavailable for Firebird.
- `function.nls_charset_id` (Rejected) SQL capability 'function.nls_charset_id' is unavailable for Firebird.
- `function.nls_charset_name` (Rejected) SQL capability 'function.nls_charset_name' is unavailable for Firebird.
- `function.nls_collation_id` (Rejected) SQL capability 'function.nls_collation_id' is unavailable for Firebird.
- `function.nls_collation_name` (Rejected) SQL capability 'function.nls_collation_name' is unavailable for Firebird.
- `function.nls_initcap` (Rejected) SQL capability 'function.nls_initcap' is unavailable for Firebird.
- `function.nls_lower` (Rejected) SQL capability 'function.nls_lower' is unavailable for Firebird.
- `function.nls_upper` (Rejected) SQL capability 'function.nls_upper' is unavailable for Firebird.
- `function.nlssort` (Rejected) SQL capability 'function.nlssort' is unavailable for Firebird.
- `function.normalize` (Rejected) SQL capability 'function.normalize' is unavailable for Firebird.
- `function.normalize_decfloat` (Supported) Native-only NORMALIZE_DECFLOAT accepts 1 argument(s). Types and semantics follow the server.
- `function.notlike` (Rejected) SQL capability 'function.notlike' is unavailable for Firebird.
- `function.npoints` (Rejected) SQL capability 'function.npoints' is unavailable for Firebird.
- `function.nth_value` (Supported) Core models NTH_VALUE as a Window function with 2 to 2 arguments. Argument, window and provider restrictions still apply.
- `function.ntile` (Supported) Core models NTILE as a Window function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.nullif` (Supported) Core models NULLIF as a Scalar function with 2 to 2 arguments. Argument, window and provider restrictions still apply.
- `function.num_nonnulls` (Rejected) SQL capability 'function.num_nonnulls' is unavailable for Firebird.
- `function.num_nulls` (Rejected) SQL capability 'function.num_nulls' is unavailable for Firebird.
- `function.numeric` (Rejected) SQL capability 'function.numeric' is unavailable for Firebird.
- `function.numeric_div_trunc` (Rejected) SQL capability 'function.numeric_div_trunc' is unavailable for Firebird.
- `function.numeric_exp` (Rejected) SQL capability 'function.numeric_exp' is unavailable for Firebird.
- `function.numeric_inc` (Rejected) SQL capability 'function.numeric_inc' is unavailable for Firebird.
- `function.numeric_larger` (Rejected) SQL capability 'function.numeric_larger' is unavailable for Firebird.
- `function.numeric_ln` (Rejected) SQL capability 'function.numeric_ln' is unavailable for Firebird.
- `function.numeric_log` (Rejected) SQL capability 'function.numeric_log' is unavailable for Firebird.
- `function.numeric_smaller` (Rejected) SQL capability 'function.numeric_smaller' is unavailable for Firebird.
- `function.numeric_sqrt` (Rejected) SQL capability 'function.numeric_sqrt' is unavailable for Firebird.
- `function.nummultirange` (Rejected) SQL capability 'function.nummultirange' is unavailable for Firebird.
- `function.numnode` (Rejected) SQL capability 'function.numnode' is unavailable for Firebird.
- `function.numrange` (Rejected) SQL capability 'function.numrange' is unavailable for Firebird.
- `function.numrange_subdiff` (Rejected) SQL capability 'function.numrange_subdiff' is unavailable for Firebird.
- `function.numtodsinterval` (Rejected) SQL capability 'function.numtodsinterval' is unavailable for Firebird.
- `function.numtoyminterval` (Rejected) SQL capability 'function.numtoyminterval' is unavailable for Firebird.
- `function.nvl2` (Rejected) SQL capability 'function.nvl2' is unavailable for Firebird.
- `function.obj_description` (Rejected) SQL capability 'function.obj_description' is unavailable for Firebird.
- `function.oct` (Rejected) SQL capability 'function.oct' is unavailable for Firebird.
- `function.octet_length` (Supported) Native-only OCTET_LENGTH accepts 1 argument(s). Types and semantics follow the server.
- `function.oid` (Rejected) SQL capability 'function.oid' is unavailable for Firebird.
- `function.oidlarger` (Rejected) SQL capability 'function.oidlarger' is unavailable for Firebird.
- `function.oidsmaller` (Rejected) SQL capability 'function.oidsmaller' is unavailable for Firebird.
- `function.ora_hash` (Rejected) SQL capability 'function.ora_hash' is unavailable for Firebird.
- `function.oracle_sysdate` (Rejected) Oracle SYSDATE is native-only because its server-clock DATE semantics are not interchangeable with provider current-timestamp functions.
- `function.ord` (Rejected) SQL capability 'function.ord' is unavailable for Firebird.
- `function.overlaps` (Rejected) SQL capability 'function.overlaps' is unavailable for Firebird.
- `function.overlay` (Supported) Native-only OVERLAY accepts 3 to 4 argument(s). Types and semantics follow the server.
- `function.parse_ident` (Rejected) SQL capability 'function.parse_ident' is unavailable for Firebird.
- `function.path` (Rejected) SQL capability 'function.path' is unavailable for Firebird.
- `function.patindex` (Rejected) SQL capability 'function.patindex' is unavailable for Firebird.
- `function.pclose` (Rejected) SQL capability 'function.pclose' is unavailable for Firebird.
- `function.percent_rank` (Supported) Core models PERCENT_RANK as a Window function with 0 to 0 arguments. Argument, window and provider restrictions still apply.
- `function.period_add` (Rejected) SQL capability 'function.period_add' is unavailable for Firebird.
- `function.period_diff` (Rejected) SQL capability 'function.period_diff' is unavailable for Firebird.
- `function.pg_backend_pid` (Rejected) SQL capability 'function.pg_backend_pid' is unavailable for Firebird.
- `function.pg_basetype` (Rejected) SQL capability 'function.pg_basetype' is unavailable for Firebird.
- `function.pg_blocking_pids` (Rejected) SQL capability 'function.pg_blocking_pids' is unavailable for Firebird.
- `function.pg_char_to_encoding` (Rejected) SQL capability 'function.pg_char_to_encoding' is unavailable for Firebird.
- `function.pg_client_encoding` (Rejected) SQL capability 'function.pg_client_encoding' is unavailable for Firebird.
- `function.pg_collation_actual_version` (Rejected) SQL capability 'function.pg_collation_actual_version' is unavailable for Firebird.
- `function.pg_collation_for` (Rejected) SQL capability 'function.pg_collation_for' is unavailable for Firebird.
- `function.pg_collation_is_visible` (Rejected) SQL capability 'function.pg_collation_is_visible' is unavailable for Firebird.
- `function.pg_column_compression` (Rejected) SQL capability 'function.pg_column_compression' is unavailable for Firebird.
- `function.pg_column_is_updatable` (Rejected) SQL capability 'function.pg_column_is_updatable' is unavailable for Firebird.
- `function.pg_column_size` (Rejected) SQL capability 'function.pg_column_size' is unavailable for Firebird.
- `function.pg_column_toast_chunk_id` (Rejected) SQL capability 'function.pg_column_toast_chunk_id' is unavailable for Firebird.
- `function.pg_conf_load_time` (Rejected) SQL capability 'function.pg_conf_load_time' is unavailable for Firebird.
- `function.pg_conversion_is_visible` (Rejected) SQL capability 'function.pg_conversion_is_visible' is unavailable for Firebird.
- `function.pg_current_snapshot` (Rejected) SQL capability 'function.pg_current_snapshot' is unavailable for Firebird.
- `function.pg_current_wal_flush_lsn` (Rejected) SQL capability 'function.pg_current_wal_flush_lsn' is unavailable for Firebird.
- `function.pg_current_wal_insert_lsn` (Rejected) SQL capability 'function.pg_current_wal_insert_lsn' is unavailable for Firebird.
- `function.pg_current_wal_lsn` (Rejected) SQL capability 'function.pg_current_wal_lsn' is unavailable for Firebird.
- `function.pg_database_collation_actual_version` (Rejected) SQL capability 'function.pg_database_collation_actual_version' is unavailable for Firebird.
- `function.pg_database_size` (Rejected) SQL capability 'function.pg_database_size' is unavailable for Firebird.
- `function.pg_describe_object` (Rejected) SQL capability 'function.pg_describe_object' is unavailable for Firebird.
- `function.pg_encoding_max_length` (Rejected) SQL capability 'function.pg_encoding_max_length' is unavailable for Firebird.
- `function.pg_encoding_to_char` (Rejected) SQL capability 'function.pg_encoding_to_char' is unavailable for Firebird.
- `function.pg_function_is_visible` (Rejected) SQL capability 'function.pg_function_is_visible' is unavailable for Firebird.
- `function.pg_get_function_arg_default` (Rejected) SQL capability 'function.pg_get_function_arg_default' is unavailable for Firebird.
- `function.pg_get_function_arguments` (Rejected) SQL capability 'function.pg_get_function_arguments' is unavailable for Firebird.
- `function.pg_get_function_identity_arguments` (Rejected) SQL capability 'function.pg_get_function_identity_arguments' is unavailable for Firebird.
- `function.pg_get_function_result` (Rejected) SQL capability 'function.pg_get_function_result' is unavailable for Firebird.
- `function.pg_get_function_sqlbody` (Rejected) SQL capability 'function.pg_get_function_sqlbody' is unavailable for Firebird.
- `function.pg_get_functiondef` (Rejected) SQL capability 'function.pg_get_functiondef' is unavailable for Firebird.
- `function.pg_get_partition_constraintdef` (Rejected) SQL capability 'function.pg_get_partition_constraintdef' is unavailable for Firebird.
- `function.pg_get_partkeydef` (Rejected) SQL capability 'function.pg_get_partkeydef' is unavailable for Firebird.
- `function.pg_get_replica_identity_index` (Rejected) SQL capability 'function.pg_get_replica_identity_index' is unavailable for Firebird.
- `function.pg_get_serial_sequence` (Rejected) SQL capability 'function.pg_get_serial_sequence' is unavailable for Firebird.
- `function.pg_get_statisticsobjdef` (Rejected) SQL capability 'function.pg_get_statisticsobjdef' is unavailable for Firebird.
- `function.pg_get_statisticsobjdef_columns` (Rejected) SQL capability 'function.pg_get_statisticsobjdef_columns' is unavailable for Firebird.
- `function.pg_get_statisticsobjdef_expressions` (Rejected) SQL capability 'function.pg_get_statisticsobjdef_expressions' is unavailable for Firebird.
- `function.pg_get_userbyid` (Rejected) SQL capability 'function.pg_get_userbyid' is unavailable for Firebird.
- `function.pg_has_role` (Rejected) SQL capability 'function.pg_has_role' is unavailable for Firebird.
- `function.pg_index_column_has_property` (Rejected) SQL capability 'function.pg_index_column_has_property' is unavailable for Firebird.
- `function.pg_index_has_property` (Rejected) SQL capability 'function.pg_index_has_property' is unavailable for Firebird.
- `function.pg_indexam_has_property` (Rejected) SQL capability 'function.pg_indexam_has_property' is unavailable for Firebird.
- `function.pg_indexes_size` (Rejected) SQL capability 'function.pg_indexes_size' is unavailable for Firebird.
- `function.pg_input_error_info` (Rejected) SQL capability 'function.pg_input_error_info' is unavailable for Firebird.
- `function.pg_input_is_valid` (Rejected) SQL capability 'function.pg_input_is_valid' is unavailable for Firebird.
- `function.pg_is_in_recovery` (Rejected) SQL capability 'function.pg_is_in_recovery' is unavailable for Firebird.
- `function.pg_is_other_temp_schema` (Rejected) SQL capability 'function.pg_is_other_temp_schema' is unavailable for Firebird.
- `function.pg_jit_available` (Rejected) SQL capability 'function.pg_jit_available' is unavailable for Firebird.
- `function.pg_last_wal_receive_lsn` (Rejected) SQL capability 'function.pg_last_wal_receive_lsn' is unavailable for Firebird.
- `function.pg_last_wal_replay_lsn` (Rejected) SQL capability 'function.pg_last_wal_replay_lsn' is unavailable for Firebird.
- `function.pg_last_xact_replay_timestamp` (Rejected) SQL capability 'function.pg_last_xact_replay_timestamp' is unavailable for Firebird.
- `function.pg_lsn` (Rejected) SQL capability 'function.pg_lsn' is unavailable for Firebird.
- `function.pg_lsn_larger` (Rejected) SQL capability 'function.pg_lsn_larger' is unavailable for Firebird.
- `function.pg_lsn_smaller` (Rejected) SQL capability 'function.pg_lsn_smaller' is unavailable for Firebird.
- `function.pg_my_temp_schema` (Rejected) SQL capability 'function.pg_my_temp_schema' is unavailable for Firebird.
- `function.pg_notification_queue_usage` (Rejected) SQL capability 'function.pg_notification_queue_usage' is unavailable for Firebird.
- `function.pg_opclass_is_visible` (Rejected) SQL capability 'function.pg_opclass_is_visible' is unavailable for Firebird.
- `function.pg_operator_is_visible` (Rejected) SQL capability 'function.pg_operator_is_visible' is unavailable for Firebird.
- `function.pg_opfamily_is_visible` (Rejected) SQL capability 'function.pg_opfamily_is_visible' is unavailable for Firebird.
- `function.pg_partition_root` (Rejected) SQL capability 'function.pg_partition_root' is unavailable for Firebird.
- `function.pg_postmaster_start_time` (Rejected) SQL capability 'function.pg_postmaster_start_time' is unavailable for Firebird.
- `function.pg_relation_filenode` (Rejected) SQL capability 'function.pg_relation_filenode' is unavailable for Firebird.
- `function.pg_relation_filepath` (Rejected) SQL capability 'function.pg_relation_filepath' is unavailable for Firebird.
- `function.pg_relation_is_publishable` (Rejected) SQL capability 'function.pg_relation_is_publishable' is unavailable for Firebird.
- `function.pg_relation_is_updatable` (Rejected) SQL capability 'function.pg_relation_is_updatable' is unavailable for Firebird.
- `function.pg_relation_size` (Rejected) SQL capability 'function.pg_relation_size' is unavailable for Firebird.
- `function.pg_safe_snapshot_blocking_pids` (Rejected) SQL capability 'function.pg_safe_snapshot_blocking_pids' is unavailable for Firebird.
- `function.pg_settings_get_flags` (Rejected) SQL capability 'function.pg_settings_get_flags' is unavailable for Firebird.
- `function.pg_size_bytes` (Rejected) SQL capability 'function.pg_size_bytes' is unavailable for Firebird.
- `function.pg_size_pretty` (Rejected) SQL capability 'function.pg_size_pretty' is unavailable for Firebird.
- `function.pg_snapshot_xmax` (Rejected) SQL capability 'function.pg_snapshot_xmax' is unavailable for Firebird.
- `function.pg_snapshot_xmin` (Rejected) SQL capability 'function.pg_snapshot_xmin' is unavailable for Firebird.
- `function.pg_stat_get_analyze_count` (Rejected) SQL capability 'function.pg_stat_get_analyze_count' is unavailable for Firebird.
- `function.pg_stat_get_autoanalyze_count` (Rejected) SQL capability 'function.pg_stat_get_autoanalyze_count' is unavailable for Firebird.
- `function.pg_stat_get_autovacuum_count` (Rejected) SQL capability 'function.pg_stat_get_autovacuum_count' is unavailable for Firebird.
- `function.pg_stat_get_backend_activity_start` (Rejected) SQL capability 'function.pg_stat_get_backend_activity_start' is unavailable for Firebird.
- `function.pg_stat_get_backend_client_port` (Rejected) SQL capability 'function.pg_stat_get_backend_client_port' is unavailable for Firebird.
- `function.pg_stat_get_backend_dbid` (Rejected) SQL capability 'function.pg_stat_get_backend_dbid' is unavailable for Firebird.
- `function.pg_stat_get_backend_pid` (Rejected) SQL capability 'function.pg_stat_get_backend_pid' is unavailable for Firebird.
- `function.pg_stat_get_backend_start` (Rejected) SQL capability 'function.pg_stat_get_backend_start' is unavailable for Firebird.
- `function.pg_stat_get_backend_userid` (Rejected) SQL capability 'function.pg_stat_get_backend_userid' is unavailable for Firebird.
- `function.pg_stat_get_backend_wait_event` (Rejected) SQL capability 'function.pg_stat_get_backend_wait_event' is unavailable for Firebird.
- `function.pg_stat_get_backend_wait_event_type` (Rejected) SQL capability 'function.pg_stat_get_backend_wait_event_type' is unavailable for Firebird.
- `function.pg_stat_get_backend_xact_start` (Rejected) SQL capability 'function.pg_stat_get_backend_xact_start' is unavailable for Firebird.
- `function.pg_stat_get_bgwriter_buf_written_clean` (Rejected) SQL capability 'function.pg_stat_get_bgwriter_buf_written_clean' is unavailable for Firebird.
- `function.pg_stat_get_bgwriter_maxwritten_clean` (Rejected) SQL capability 'function.pg_stat_get_bgwriter_maxwritten_clean' is unavailable for Firebird.
- `function.pg_stat_get_blocks_fetched` (Rejected) SQL capability 'function.pg_stat_get_blocks_fetched' is unavailable for Firebird.
- `function.pg_stat_get_blocks_hit` (Rejected) SQL capability 'function.pg_stat_get_blocks_hit' is unavailable for Firebird.
- `function.pg_stat_get_buf_alloc` (Rejected) SQL capability 'function.pg_stat_get_buf_alloc' is unavailable for Firebird.
- `function.pg_stat_get_checkpointer_buffers_written` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_buffers_written' is unavailable for Firebird.
- `function.pg_stat_get_checkpointer_num_requested` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_num_requested' is unavailable for Firebird.
- `function.pg_stat_get_checkpointer_num_timed` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_num_timed' is unavailable for Firebird.
- `function.pg_stat_get_checkpointer_restartpoints_performed` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_restartpoints_performed' is unavailable for Firebird.
- `function.pg_stat_get_checkpointer_restartpoints_requested` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_restartpoints_requested' is unavailable for Firebird.
- `function.pg_stat_get_checkpointer_restartpoints_timed` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_restartpoints_timed' is unavailable for Firebird.
- `function.pg_stat_get_checkpointer_sync_time` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_sync_time' is unavailable for Firebird.
- `function.pg_stat_get_checkpointer_write_time` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_write_time' is unavailable for Firebird.
- `function.pg_stat_get_db_active_time` (Rejected) SQL capability 'function.pg_stat_get_db_active_time' is unavailable for Firebird.
- `function.pg_stat_get_db_blk_read_time` (Rejected) SQL capability 'function.pg_stat_get_db_blk_read_time' is unavailable for Firebird.
- `function.pg_stat_get_db_blk_write_time` (Rejected) SQL capability 'function.pg_stat_get_db_blk_write_time' is unavailable for Firebird.
- `function.pg_stat_get_db_blocks_fetched` (Rejected) SQL capability 'function.pg_stat_get_db_blocks_fetched' is unavailable for Firebird.
- `function.pg_stat_get_db_blocks_hit` (Rejected) SQL capability 'function.pg_stat_get_db_blocks_hit' is unavailable for Firebird.
- `function.pg_stat_get_db_checksum_failures` (Rejected) SQL capability 'function.pg_stat_get_db_checksum_failures' is unavailable for Firebird.
- `function.pg_stat_get_db_checksum_last_failure` (Rejected) SQL capability 'function.pg_stat_get_db_checksum_last_failure' is unavailable for Firebird.
- `function.pg_stat_get_db_conflict_all` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_all' is unavailable for Firebird.
- `function.pg_stat_get_db_conflict_bufferpin` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_bufferpin' is unavailable for Firebird.
- `function.pg_stat_get_db_conflict_lock` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_lock' is unavailable for Firebird.
- `function.pg_stat_get_db_conflict_logicalslot` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_logicalslot' is unavailable for Firebird.
- `function.pg_stat_get_db_conflict_snapshot` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_snapshot' is unavailable for Firebird.
- `function.pg_stat_get_db_conflict_startup_deadlock` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_startup_deadlock' is unavailable for Firebird.
- `function.pg_stat_get_db_conflict_tablespace` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_tablespace' is unavailable for Firebird.
- `function.pg_stat_get_db_deadlocks` (Rejected) SQL capability 'function.pg_stat_get_db_deadlocks' is unavailable for Firebird.
- `function.pg_stat_get_db_idle_in_transaction_time` (Rejected) SQL capability 'function.pg_stat_get_db_idle_in_transaction_time' is unavailable for Firebird.
- `function.pg_stat_get_db_numbackends` (Rejected) SQL capability 'function.pg_stat_get_db_numbackends' is unavailable for Firebird.
- `function.pg_stat_get_db_session_time` (Rejected) SQL capability 'function.pg_stat_get_db_session_time' is unavailable for Firebird.
- `function.pg_stat_get_db_sessions` (Rejected) SQL capability 'function.pg_stat_get_db_sessions' is unavailable for Firebird.
- `function.pg_stat_get_db_sessions_abandoned` (Rejected) SQL capability 'function.pg_stat_get_db_sessions_abandoned' is unavailable for Firebird.
- `function.pg_stat_get_db_sessions_fatal` (Rejected) SQL capability 'function.pg_stat_get_db_sessions_fatal' is unavailable for Firebird.
- `function.pg_stat_get_db_sessions_killed` (Rejected) SQL capability 'function.pg_stat_get_db_sessions_killed' is unavailable for Firebird.
- `function.pg_stat_get_db_stat_reset_time` (Rejected) SQL capability 'function.pg_stat_get_db_stat_reset_time' is unavailable for Firebird.
- `function.pg_stat_get_db_temp_bytes` (Rejected) SQL capability 'function.pg_stat_get_db_temp_bytes' is unavailable for Firebird.
- `function.pg_stat_get_db_temp_files` (Rejected) SQL capability 'function.pg_stat_get_db_temp_files' is unavailable for Firebird.
- `function.pg_stat_get_db_tuples_deleted` (Rejected) SQL capability 'function.pg_stat_get_db_tuples_deleted' is unavailable for Firebird.
- `function.pg_stat_get_db_tuples_fetched` (Rejected) SQL capability 'function.pg_stat_get_db_tuples_fetched' is unavailable for Firebird.
- `function.pg_stat_get_db_tuples_inserted` (Rejected) SQL capability 'function.pg_stat_get_db_tuples_inserted' is unavailable for Firebird.
- `function.pg_stat_get_db_tuples_returned` (Rejected) SQL capability 'function.pg_stat_get_db_tuples_returned' is unavailable for Firebird.
- `function.pg_stat_get_db_tuples_updated` (Rejected) SQL capability 'function.pg_stat_get_db_tuples_updated' is unavailable for Firebird.
- `function.pg_stat_get_db_xact_commit` (Rejected) SQL capability 'function.pg_stat_get_db_xact_commit' is unavailable for Firebird.
- `function.pg_stat_get_db_xact_rollback` (Rejected) SQL capability 'function.pg_stat_get_db_xact_rollback' is unavailable for Firebird.
- `function.pg_stat_get_dead_tuples` (Rejected) SQL capability 'function.pg_stat_get_dead_tuples' is unavailable for Firebird.
- `function.pg_stat_get_function_calls` (Rejected) SQL capability 'function.pg_stat_get_function_calls' is unavailable for Firebird.
- `function.pg_stat_get_function_self_time` (Rejected) SQL capability 'function.pg_stat_get_function_self_time' is unavailable for Firebird.
- `function.pg_stat_get_function_total_time` (Rejected) SQL capability 'function.pg_stat_get_function_total_time' is unavailable for Firebird.
- `function.pg_stat_get_ins_since_vacuum` (Rejected) SQL capability 'function.pg_stat_get_ins_since_vacuum' is unavailable for Firebird.
- `function.pg_stat_get_last_analyze_time` (Rejected) SQL capability 'function.pg_stat_get_last_analyze_time' is unavailable for Firebird.
- `function.pg_stat_get_last_autoanalyze_time` (Rejected) SQL capability 'function.pg_stat_get_last_autoanalyze_time' is unavailable for Firebird.
- `function.pg_stat_get_last_autovacuum_time` (Rejected) SQL capability 'function.pg_stat_get_last_autovacuum_time' is unavailable for Firebird.
- `function.pg_stat_get_last_vacuum_time` (Rejected) SQL capability 'function.pg_stat_get_last_vacuum_time' is unavailable for Firebird.
- `function.pg_stat_get_lastscan` (Rejected) SQL capability 'function.pg_stat_get_lastscan' is unavailable for Firebird.
- `function.pg_stat_get_live_tuples` (Rejected) SQL capability 'function.pg_stat_get_live_tuples' is unavailable for Firebird.
- `function.pg_stat_get_mod_since_analyze` (Rejected) SQL capability 'function.pg_stat_get_mod_since_analyze' is unavailable for Firebird.
- `function.pg_stat_get_numscans` (Rejected) SQL capability 'function.pg_stat_get_numscans' is unavailable for Firebird.
- `function.pg_stat_get_snapshot_timestamp` (Rejected) SQL capability 'function.pg_stat_get_snapshot_timestamp' is unavailable for Firebird.
- `function.pg_stat_get_tuples_deleted` (Rejected) SQL capability 'function.pg_stat_get_tuples_deleted' is unavailable for Firebird.
- `function.pg_stat_get_tuples_fetched` (Rejected) SQL capability 'function.pg_stat_get_tuples_fetched' is unavailable for Firebird.
- `function.pg_stat_get_tuples_hot_updated` (Rejected) SQL capability 'function.pg_stat_get_tuples_hot_updated' is unavailable for Firebird.
- `function.pg_stat_get_tuples_inserted` (Rejected) SQL capability 'function.pg_stat_get_tuples_inserted' is unavailable for Firebird.
- `function.pg_stat_get_tuples_newpage_updated` (Rejected) SQL capability 'function.pg_stat_get_tuples_newpage_updated' is unavailable for Firebird.
- `function.pg_stat_get_tuples_returned` (Rejected) SQL capability 'function.pg_stat_get_tuples_returned' is unavailable for Firebird.
- `function.pg_stat_get_tuples_updated` (Rejected) SQL capability 'function.pg_stat_get_tuples_updated' is unavailable for Firebird.
- `function.pg_stat_get_vacuum_count` (Rejected) SQL capability 'function.pg_stat_get_vacuum_count' is unavailable for Firebird.
- `function.pg_stat_get_xact_blocks_fetched` (Rejected) SQL capability 'function.pg_stat_get_xact_blocks_fetched' is unavailable for Firebird.
- `function.pg_stat_get_xact_blocks_hit` (Rejected) SQL capability 'function.pg_stat_get_xact_blocks_hit' is unavailable for Firebird.
- `function.pg_stat_get_xact_function_calls` (Rejected) SQL capability 'function.pg_stat_get_xact_function_calls' is unavailable for Firebird.
- `function.pg_stat_get_xact_function_self_time` (Rejected) SQL capability 'function.pg_stat_get_xact_function_self_time' is unavailable for Firebird.
- `function.pg_stat_get_xact_function_total_time` (Rejected) SQL capability 'function.pg_stat_get_xact_function_total_time' is unavailable for Firebird.
- `function.pg_stat_get_xact_numscans` (Rejected) SQL capability 'function.pg_stat_get_xact_numscans' is unavailable for Firebird.
- `function.pg_stat_get_xact_tuples_deleted` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_deleted' is unavailable for Firebird.
- `function.pg_stat_get_xact_tuples_fetched` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_fetched' is unavailable for Firebird.
- `function.pg_stat_get_xact_tuples_hot_updated` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_hot_updated' is unavailable for Firebird.
- `function.pg_stat_get_xact_tuples_inserted` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_inserted' is unavailable for Firebird.
- `function.pg_stat_get_xact_tuples_newpage_updated` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_newpage_updated' is unavailable for Firebird.
- `function.pg_stat_get_xact_tuples_returned` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_returned' is unavailable for Firebird.
- `function.pg_stat_get_xact_tuples_updated` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_updated' is unavailable for Firebird.
- `function.pg_statistics_obj_is_visible` (Rejected) SQL capability 'function.pg_statistics_obj_is_visible' is unavailable for Firebird.
- `function.pg_table_is_visible` (Rejected) SQL capability 'function.pg_table_is_visible' is unavailable for Firebird.
- `function.pg_table_size` (Rejected) SQL capability 'function.pg_table_size' is unavailable for Firebird.
- `function.pg_tablespace_size` (Rejected) SQL capability 'function.pg_tablespace_size' is unavailable for Firebird.
- `function.pg_total_relation_size` (Rejected) SQL capability 'function.pg_total_relation_size' is unavailable for Firebird.
- `function.pg_trigger_depth` (Rejected) SQL capability 'function.pg_trigger_depth' is unavailable for Firebird.
- `function.pg_ts_config_is_visible` (Rejected) SQL capability 'function.pg_ts_config_is_visible' is unavailable for Firebird.
- `function.pg_ts_dict_is_visible` (Rejected) SQL capability 'function.pg_ts_dict_is_visible' is unavailable for Firebird.
- `function.pg_ts_parser_is_visible` (Rejected) SQL capability 'function.pg_ts_parser_is_visible' is unavailable for Firebird.
- `function.pg_ts_template_is_visible` (Rejected) SQL capability 'function.pg_ts_template_is_visible' is unavailable for Firebird.
- `function.pg_type_is_visible` (Rejected) SQL capability 'function.pg_type_is_visible' is unavailable for Firebird.
- `function.pg_typeof` (Rejected) SQL capability 'function.pg_typeof' is unavailable for Firebird.
- `function.pg_visible_in_snapshot` (Rejected) SQL capability 'function.pg_visible_in_snapshot' is unavailable for Firebird.
- `function.pg_wal_lsn_diff` (Rejected) SQL capability 'function.pg_wal_lsn_diff' is unavailable for Firebird.
- `function.pg_walfile_name` (Rejected) SQL capability 'function.pg_walfile_name' is unavailable for Firebird.
- `function.phraseto_tsquery` (Rejected) SQL capability 'function.phraseto_tsquery' is unavailable for Firebird.
- `function.pi` (Supported) Native-only PI accepts 0 argument(s). Types and semantics follow the server.
- `function.plainto_tsquery` (Rejected) SQL capability 'function.plainto_tsquery' is unavailable for Firebird.
- `function.point` (Rejected) SQL capability 'function.point' is unavailable for Firebird.
- `function.polygon` (Rejected) SQL capability 'function.polygon' is unavailable for Firebird.
- `function.popen` (Rejected) SQL capability 'function.popen' is unavailable for Firebird.
- `function.position` (Supported) POSITION(needle IN haystack) uses the canonical string-search operation. Firebird also accepts comma syntax and a native-only optional start position.
- `function.pow` (Rejected) SQL capability 'function.pow' is unavailable for Firebird.
- `function.power` (Supported) Native-only POWER accepts 2 argument(s). Types and semantics follow the server.
- `function.printf` (Rejected) SQL capability 'function.printf' is unavailable for Firebird.
- `function.ps_current_thread_id` (Rejected) SQL capability 'function.ps_current_thread_id' is unavailable for Firebird.
- `function.ps_thread_id` (Rejected) SQL capability 'function.ps_thread_id' is unavailable for Firebird.
- `function.qualified` (Supported) Provider-native qualified function identifiers preserve database/schema/package qualification for same-provider compilation. Cross-provider namespace identity remains fail-closed rather than being silently reinterpreted.
- `function.quantize` (Supported) Native-only QUANTIZE accepts 2 argument(s). Types and semantics follow the server.
- `function.querytree` (Rejected) SQL capability 'function.querytree' is unavailable for Firebird.
- `function.quote` (Rejected) SQL capability 'function.quote' is unavailable for Firebird.
- `function.quote_ident` (Rejected) SQL capability 'function.quote_ident' is unavailable for Firebird.
- `function.quote_literal` (Rejected) SQL capability 'function.quote_literal' is unavailable for Firebird.
- `function.quote_nullable` (Rejected) SQL capability 'function.quote_nullable' is unavailable for Firebird.
- `function.quoted_identifier` (Supported) Provider-native quoted function identifiers preserve per-part quote intent and case-sensitive identity for same-provider compilation. Cross-provider quoted function identity remains fail-closed because delimiter, case-folding, and namespace semantics are provider-bound.
- `function.quotename` (Rejected) SQL capability 'function.quotename' is unavailable for Firebird.
- `function.radians` (Rejected) SQL capability 'function.radians' is unavailable for Firebird.
- `function.radius` (Rejected) SQL capability 'function.radius' is unavailable for Firebird.
- `function.rand` (Supported) Native RAND() with no seed.
- `function.random_bytes` (Rejected) SQL capability 'function.random_bytes' is unavailable for Firebird.
- `function.randomblob` (Rejected) SQL capability 'function.randomblob' is unavailable for Firebird.
- `function.range_agg` (Rejected) SQL capability 'function.range_agg' is unavailable for Firebird.
- `function.range_intersect_agg` (Rejected) SQL capability 'function.range_intersect_agg' is unavailable for Firebird.
- `function.range_merge` (Rejected) SQL capability 'function.range_merge' is unavailable for Firebird.
- `function.rank` (Supported) Core models RANK as a Window function with 0 to 0 arguments. Argument, window and provider restrictions still apply.
- `function.raw_to_uuid` (Rejected) SQL capability 'function.raw_to_uuid' is unavailable for Firebird.
- `function.rawtohex` (Rejected) SQL capability 'function.rawtohex' is unavailable for Firebird.
- `function.rawtonhex` (Rejected) SQL capability 'function.rawtonhex' is unavailable for Firebird.
- `function.rdb$role_in_use` (Supported) Native-only RDB$ROLE_IN_USE accepts 1 argument(s). Types and semantics follow the server.
- `function.regexp_count` (Rejected) SQL capability 'function.regexp_count' is unavailable for Firebird.
- `function.regexp_instr` (Rejected) SQL capability 'function.regexp_instr' is unavailable for Firebird.
- `function.regexp_match` (Rejected) SQL capability 'function.regexp_match' is unavailable for Firebird.
- `function.regexp_replace` (Rejected) SQL capability 'function.regexp_replace' is unavailable for Firebird.
- `function.regexp_split_to_array` (Rejected) SQL capability 'function.regexp_split_to_array' is unavailable for Firebird.
- `function.regexp_substr` (Rejected) SQL capability 'function.regexp_substr' is unavailable for Firebird.
- `function.regr_avgx` (Supported) Native-only REGR_AVGX accepts 2 expression(s) without DISTINCT, FILTER or OVER.
- `function.regr_avgy` (Supported) Native-only REGR_AVGY accepts 2 expression(s) without DISTINCT, FILTER or OVER.
- `function.regr_count` (Supported) Native-only REGR_COUNT accepts 2 expression(s) without DISTINCT, FILTER or OVER.
- `function.regr_intercept` (Supported) Native-only REGR_INTERCEPT accepts 2 expression(s) without DISTINCT, FILTER or OVER.
- `function.regr_r2` (Supported) Native-only REGR_R2 accepts 2 expression(s) without DISTINCT, FILTER or OVER.
- `function.regr_slope` (Supported) Native-only REGR_SLOPE accepts 2 expression(s) without DISTINCT, FILTER or OVER.
- `function.regr_sxx` (Supported) Native-only REGR_SXX accepts 2 expression(s) without DISTINCT, FILTER or OVER.
- `function.regr_sxy` (Supported) Native-only REGR_SXY accepts 2 expression(s) without DISTINCT, FILTER or OVER.
- `function.regr_syy` (Supported) Native-only REGR_SYY accepts 2 expression(s) without DISTINCT, FILTER or OVER.
- `function.remainder` (Rejected) SQL capability 'function.remainder' is unavailable for Firebird.
- `function.replace` (Supported) Native-only REPLACE accepts three arguments. Oracle also accepts two. Cross-provider collation, NULL and truncation semantics are not guaranteed.
- `function.reverse` (Supported) Native-only REVERSE accepts 1 argument(s). Types and semantics follow the server.
- `function.right` (Supported) Native-only RIGHT accepts 2 argument(s). Types and semantics follow the server.
- `function.right_shift` (Rejected) SQL capability 'function.right_shift' is unavailable for Firebird.
- `function.roles_graphml` (Rejected) SQL capability 'function.roles_graphml' is unavailable for Firebird.
- `function.round` (Supported) Core models ROUND as a Scalar function with 1 to 2 arguments. Argument, window and provider restrictions still apply.
- `function.round.one_argument` (Supported) One-argument ROUND uses an explicit zero scale on SQL Server. Numeric result types and tie handling follow the target.
- `function.round_ties_to_even` (Rejected) SQL capability 'function.round_ties_to_even' is unavailable for Firebird.
- `function.row_number` (Supported) Core models ROW_NUMBER as a Window function with 0 to 0 arguments. Argument, window and provider restrictions still apply.
- `function.row_security_active` (Rejected) SQL capability 'function.row_security_active' is unavailable for Firebird.
- `function.rowidtochar` (Rejected) SQL capability 'function.rowidtochar' is unavailable for Firebird.
- `function.rowidtonchar` (Rejected) SQL capability 'function.rowidtonchar' is unavailable for Firebird.
- `function.rpad` (Supported) Native-only RPAD accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.rtrim` (Translated) Firebird uses TRIM with LEADING or TRAILING for a single unqualified argument.
- `function.scale` (Rejected) SQL capability 'function.scale' is unavailable for Firebird.
- `function.sec_to_time` (Rejected) SQL capability 'function.sec_to_time' is unavailable for Firebird.
- `function.session_user` (Rejected) SQL capability 'function.session_user' is unavailable for Firebird.
- `function.set_bit` (Rejected) SQL capability 'function.set_bit' is unavailable for Firebird.
- `function.set_byte` (Rejected) SQL capability 'function.set_byte' is unavailable for Firebird.
- `function.set_masklen` (Rejected) SQL capability 'function.set_masklen' is unavailable for Firebird.
- `function.setweight` (Rejected) SQL capability 'function.setweight' is unavailable for Firebird.
- `function.sha` (Rejected) SQL capability 'function.sha' is unavailable for Firebird.
- `function.sha1` (Rejected) SQL capability 'function.sha1' is unavailable for Firebird.
- `function.sha2` (Rejected) SQL capability 'function.sha2' is unavailable for Firebird.
- `function.sha224` (Rejected) SQL capability 'function.sha224' is unavailable for Firebird.
- `function.sha256` (Rejected) SQL capability 'function.sha256' is unavailable for Firebird.
- `function.sha384` (Rejected) SQL capability 'function.sha384' is unavailable for Firebird.
- `function.sha512` (Rejected) SQL capability 'function.sha512' is unavailable for Firebird.
- `function.shobj_description` (Rejected) SQL capability 'function.shobj_description' is unavailable for Firebird.
- `function.sign` (Supported) Native-only SIGN accepts 1 argument(s). Types and semantics follow the server.
- `function.similar_to_escape` (Rejected) SQL capability 'function.similar_to_escape' is unavailable for Firebird.
- `function.sin` (Supported) Core models SIN as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.sind` (Rejected) SQL capability 'function.sind' is unavailable for Firebird.
- `function.sinh` (Supported) Native-only SINH accepts 1 argument(s). Types and semantics follow the server.
- `function.skewness_pop` (Rejected) SQL capability 'function.skewness_pop' is unavailable for Firebird.
- `function.skewness_samp` (Rejected) SQL capability 'function.skewness_samp' is unavailable for Firebird.
- `function.slope` (Rejected) SQL capability 'function.slope' is unavailable for Firebird.
- `function.soundex` (Rejected) SQL capability 'function.soundex' is unavailable for Firebird.
- `function.space` (Rejected) SQL capability 'function.space' is unavailable for Firebird.
- `function.split_part` (Rejected) SQL capability 'function.split_part' is unavailable for Firebird.
- `function.sqlite_compileoption_get` (Rejected) SQL capability 'function.sqlite_compileoption_get' is unavailable for Firebird.
- `function.sqlite_compileoption_used` (Rejected) SQL capability 'function.sqlite_compileoption_used' is unavailable for Firebird.
- `function.sqlite_source_id` (Rejected) SQL capability 'function.sqlite_source_id' is unavailable for Firebird.
- `function.sqlite_version` (Rejected) SQL capability 'function.sqlite_version' is unavailable for Firebird.
- `function.sqrt` (Supported) Core models SQRT as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.square` (Rejected) SQL capability 'function.square' is unavailable for Firebird.
- `function.st_area` (Rejected) SQL capability 'function.st_area' is unavailable for Firebird.
- `function.st_asbinary` (Rejected) SQL capability 'function.st_asbinary' is unavailable for Firebird.
- `function.st_asgeojson` (Rejected) SQL capability 'function.st_asgeojson' is unavailable for Firebird.
- `function.st_astext` (Rejected) SQL capability 'function.st_astext' is unavailable for Firebird.
- `function.st_aswkb` (Rejected) SQL capability 'function.st_aswkb' is unavailable for Firebird.
- `function.st_aswkt` (Rejected) SQL capability 'function.st_aswkt' is unavailable for Firebird.
- `function.st_buffer` (Rejected) SQL capability 'function.st_buffer' is unavailable for Firebird.
- `function.st_buffer_strategy` (Rejected) SQL capability 'function.st_buffer_strategy' is unavailable for Firebird.
- `function.st_centroid` (Rejected) SQL capability 'function.st_centroid' is unavailable for Firebird.
- `function.st_collect` (Rejected) SQL capability 'function.st_collect' is unavailable for Firebird.
- `function.st_contains` (Rejected) SQL capability 'function.st_contains' is unavailable for Firebird.
- `function.st_convexhull` (Rejected) SQL capability 'function.st_convexhull' is unavailable for Firebird.
- `function.st_crosses` (Rejected) SQL capability 'function.st_crosses' is unavailable for Firebird.
- `function.st_difference` (Rejected) SQL capability 'function.st_difference' is unavailable for Firebird.
- `function.st_dimension` (Rejected) SQL capability 'function.st_dimension' is unavailable for Firebird.
- `function.st_disjoint` (Rejected) SQL capability 'function.st_disjoint' is unavailable for Firebird.
- `function.st_distance` (Rejected) SQL capability 'function.st_distance' is unavailable for Firebird.
- `function.st_distance_sphere` (Rejected) SQL capability 'function.st_distance_sphere' is unavailable for Firebird.
- `function.st_endpoint` (Rejected) SQL capability 'function.st_endpoint' is unavailable for Firebird.
- `function.st_envelope` (Rejected) SQL capability 'function.st_envelope' is unavailable for Firebird.
- `function.st_equals` (Rejected) SQL capability 'function.st_equals' is unavailable for Firebird.
- `function.st_exteriorring` (Rejected) SQL capability 'function.st_exteriorring' is unavailable for Firebird.
- `function.st_frechetdistance` (Rejected) SQL capability 'function.st_frechetdistance' is unavailable for Firebird.
- `function.st_geohash` (Rejected) SQL capability 'function.st_geohash' is unavailable for Firebird.
- `function.st_geomcollfromtext` (Rejected) SQL capability 'function.st_geomcollfromtext' is unavailable for Firebird.
- `function.st_geomcollfromtxt` (Rejected) SQL capability 'function.st_geomcollfromtxt' is unavailable for Firebird.
- `function.st_geomcollfromwkb` (Rejected) SQL capability 'function.st_geomcollfromwkb' is unavailable for Firebird.
- `function.st_geometrycollectionfromtext` (Rejected) SQL capability 'function.st_geometrycollectionfromtext' is unavailable for Firebird.
- `function.st_geometrycollectionfromwkb` (Rejected) SQL capability 'function.st_geometrycollectionfromwkb' is unavailable for Firebird.
- `function.st_geometryfromtext` (Rejected) SQL capability 'function.st_geometryfromtext' is unavailable for Firebird.
- `function.st_geometryfromwkb` (Rejected) SQL capability 'function.st_geometryfromwkb' is unavailable for Firebird.
- `function.st_geometryn` (Rejected) SQL capability 'function.st_geometryn' is unavailable for Firebird.
- `function.st_geometrytype` (Rejected) SQL capability 'function.st_geometrytype' is unavailable for Firebird.
- `function.st_geomfromgeojson` (Rejected) SQL capability 'function.st_geomfromgeojson' is unavailable for Firebird.
- `function.st_geomfromtext` (Rejected) SQL capability 'function.st_geomfromtext' is unavailable for Firebird.
- `function.st_geomfromwkb` (Rejected) SQL capability 'function.st_geomfromwkb' is unavailable for Firebird.
- `function.st_hausdorffdistance` (Rejected) SQL capability 'function.st_hausdorffdistance' is unavailable for Firebird.
- `function.st_interiorringn` (Rejected) SQL capability 'function.st_interiorringn' is unavailable for Firebird.
- `function.st_intersection` (Rejected) SQL capability 'function.st_intersection' is unavailable for Firebird.
- `function.st_intersects` (Rejected) SQL capability 'function.st_intersects' is unavailable for Firebird.
- `function.st_isclosed` (Rejected) SQL capability 'function.st_isclosed' is unavailable for Firebird.
- `function.st_isempty` (Rejected) SQL capability 'function.st_isempty' is unavailable for Firebird.
- `function.st_issimple` (Rejected) SQL capability 'function.st_issimple' is unavailable for Firebird.
- `function.st_isvalid` (Rejected) SQL capability 'function.st_isvalid' is unavailable for Firebird.
- `function.st_latfromgeohash` (Rejected) SQL capability 'function.st_latfromgeohash' is unavailable for Firebird.
- `function.st_latitude` (Rejected) SQL capability 'function.st_latitude' is unavailable for Firebird.
- `function.st_length` (Rejected) SQL capability 'function.st_length' is unavailable for Firebird.
- `function.st_linefromtext` (Rejected) SQL capability 'function.st_linefromtext' is unavailable for Firebird.
- `function.st_linefromwkb` (Rejected) SQL capability 'function.st_linefromwkb' is unavailable for Firebird.
- `function.st_lineinterpolatepoint` (Rejected) SQL capability 'function.st_lineinterpolatepoint' is unavailable for Firebird.
- `function.st_lineinterpolatepoints` (Rejected) SQL capability 'function.st_lineinterpolatepoints' is unavailable for Firebird.
- `function.st_linestringfromtext` (Rejected) SQL capability 'function.st_linestringfromtext' is unavailable for Firebird.
- `function.st_linestringfromwkb` (Rejected) SQL capability 'function.st_linestringfromwkb' is unavailable for Firebird.
- `function.st_longfromgeohash` (Rejected) SQL capability 'function.st_longfromgeohash' is unavailable for Firebird.
- `function.st_longitude` (Rejected) SQL capability 'function.st_longitude' is unavailable for Firebird.
- `function.st_makeenvelope` (Rejected) SQL capability 'function.st_makeenvelope' is unavailable for Firebird.
- `function.st_mlinefromtext` (Rejected) SQL capability 'function.st_mlinefromtext' is unavailable for Firebird.
- `function.st_mlinefromwkb` (Rejected) SQL capability 'function.st_mlinefromwkb' is unavailable for Firebird.
- `function.st_mpointfromtext` (Rejected) SQL capability 'function.st_mpointfromtext' is unavailable for Firebird.
- `function.st_mpointfromwkb` (Rejected) SQL capability 'function.st_mpointfromwkb' is unavailable for Firebird.
- `function.st_mpolyfromtext` (Rejected) SQL capability 'function.st_mpolyfromtext' is unavailable for Firebird.
- `function.st_mpolyfromwkb` (Rejected) SQL capability 'function.st_mpolyfromwkb' is unavailable for Firebird.
- `function.st_multilinestringfromtext` (Rejected) SQL capability 'function.st_multilinestringfromtext' is unavailable for Firebird.
- `function.st_multilinestringfromwkb` (Rejected) SQL capability 'function.st_multilinestringfromwkb' is unavailable for Firebird.
- `function.st_multipointfromtext` (Rejected) SQL capability 'function.st_multipointfromtext' is unavailable for Firebird.
- `function.st_multipointfromwkb` (Rejected) SQL capability 'function.st_multipointfromwkb' is unavailable for Firebird.
- `function.st_multipolygonfromtext` (Rejected) SQL capability 'function.st_multipolygonfromtext' is unavailable for Firebird.
- `function.st_multipolygonfromwkb` (Rejected) SQL capability 'function.st_multipolygonfromwkb' is unavailable for Firebird.
- `function.st_numgeometries` (Rejected) SQL capability 'function.st_numgeometries' is unavailable for Firebird.
- `function.st_numinteriorring` (Rejected) SQL capability 'function.st_numinteriorring' is unavailable for Firebird.
- `function.st_numinteriorrings` (Rejected) SQL capability 'function.st_numinteriorrings' is unavailable for Firebird.
- `function.st_numpoints` (Rejected) SQL capability 'function.st_numpoints' is unavailable for Firebird.
- `function.st_overlaps` (Rejected) SQL capability 'function.st_overlaps' is unavailable for Firebird.
- `function.st_pointatdistance` (Rejected) SQL capability 'function.st_pointatdistance' is unavailable for Firebird.
- `function.st_pointfromgeohash` (Rejected) SQL capability 'function.st_pointfromgeohash' is unavailable for Firebird.
- `function.st_pointfromtext` (Rejected) SQL capability 'function.st_pointfromtext' is unavailable for Firebird.
- `function.st_pointfromwkb` (Rejected) SQL capability 'function.st_pointfromwkb' is unavailable for Firebird.
- `function.st_pointn` (Rejected) SQL capability 'function.st_pointn' is unavailable for Firebird.
- `function.st_polyfromtext` (Rejected) SQL capability 'function.st_polyfromtext' is unavailable for Firebird.
- `function.st_polyfromwkb` (Rejected) SQL capability 'function.st_polyfromwkb' is unavailable for Firebird.
- `function.st_polygonfromtext` (Rejected) SQL capability 'function.st_polygonfromtext' is unavailable for Firebird.
- `function.st_polygonfromwkb` (Rejected) SQL capability 'function.st_polygonfromwkb' is unavailable for Firebird.
- `function.st_simplify` (Rejected) SQL capability 'function.st_simplify' is unavailable for Firebird.
- `function.st_srid` (Rejected) SQL capability 'function.st_srid' is unavailable for Firebird.
- `function.st_startpoint` (Rejected) SQL capability 'function.st_startpoint' is unavailable for Firebird.
- `function.st_swapxy` (Rejected) SQL capability 'function.st_swapxy' is unavailable for Firebird.
- `function.st_symdifference` (Rejected) SQL capability 'function.st_symdifference' is unavailable for Firebird.
- `function.st_touches` (Rejected) SQL capability 'function.st_touches' is unavailable for Firebird.
- `function.st_transform` (Rejected) SQL capability 'function.st_transform' is unavailable for Firebird.
- `function.st_union` (Rejected) SQL capability 'function.st_union' is unavailable for Firebird.
- `function.st_validate` (Rejected) SQL capability 'function.st_validate' is unavailable for Firebird.
- `function.st_within` (Rejected) SQL capability 'function.st_within' is unavailable for Firebird.
- `function.st_x` (Rejected) SQL capability 'function.st_x' is unavailable for Firebird.
- `function.st_y` (Rejected) SQL capability 'function.st_y' is unavailable for Firebird.
- `function.standard_hash` (Rejected) SQL capability 'function.standard_hash' is unavailable for Firebird.
- `function.starts_with` (Rejected) SQL capability 'function.starts_with' is unavailable for Firebird.
- `function.statement_digest` (Rejected) SQL capability 'function.statement_digest' is unavailable for Firebird.
- `function.statement_digest_text` (Rejected) SQL capability 'function.statement_digest_text' is unavailable for Firebird.
- `function.statement_timestamp` (Rejected) SQL capability 'function.statement_timestamp' is unavailable for Firebird.
- `function.stats_mode` (Rejected) SQL capability 'function.stats_mode' is unavailable for Firebird.
- `function.std` (Rejected) SQL capability 'function.std' is unavailable for Firebird.
- `function.stddev` (Rejected) SQL capability 'function.stddev' is unavailable for Firebird.
- `function.stddev_pop` (Supported) Native-only STDDEV_POP accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.stddev_samp` (Supported) Native-only STDDEV_SAMP accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.stdev` (Rejected) SQL capability 'function.stdev' is unavailable for Firebird.
- `function.stdevp` (Rejected) SQL capability 'function.stdevp' is unavailable for Firebird.
- `function.str_to_date` (Rejected) SQL capability 'function.str_to_date' is unavailable for Firebird.
- `function.strcmp` (Rejected) SQL capability 'function.strcmp' is unavailable for Firebird.
- `function.strftime` (Rejected) SQL capability 'function.strftime' is unavailable for Firebird.
- `function.string_escape` (Rejected) SQL capability 'function.string_escape' is unavailable for Firebird.
- `function.string_to_array` (Rejected) SQL capability 'function.string_to_array' is unavailable for Firebird.
- `function.strip` (Rejected) SQL capability 'function.strip' is unavailable for Firebird.
- `function.stuff` (Rejected) SQL capability 'function.stuff' is unavailable for Firebird.
- `function.subdate` (Rejected) SQL capability 'function.subdate' is unavailable for Firebird.
- `function.substr` (Rejected) SQL capability 'function.substr' is unavailable for Firebird.
- `function.substr2` (Rejected) SQL capability 'function.substr2' is unavailable for Firebird.
- `function.substr4` (Rejected) SQL capability 'function.substr4' is unavailable for Firebird.
- `function.substrb` (Rejected) SQL capability 'function.substrb' is unavailable for Firebird.
- `function.substrc` (Rejected) SQL capability 'function.substrc' is unavailable for Firebird.
- `function.substring` (Supported) Native-only SUBSTRING accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.substring_index` (Rejected) SQL capability 'function.substring_index' is unavailable for Firebird.
- `function.subtime` (Rejected) SQL capability 'function.subtime' is unavailable for Firebird.
- `function.subtype` (Rejected) SQL capability 'function.subtype' is unavailable for Firebird.
- `function.sum` (Supported) Core models SUM as a Aggregate function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.sys_context` (Rejected) SQL capability 'function.sys_context' is unavailable for Firebird.
- `function.sys_extract_utc` (Rejected) SQL capability 'function.sys_extract_utc' is unavailable for Firebird.
- `function.sys_guid` (Rejected) SQL capability 'function.sys_guid' is unavailable for Firebird.
- `function.system_user` (Rejected) SQL capability 'function.system_user' is unavailable for Firebird.
- `function.tan` (Supported) Core models TAN as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.tand` (Rejected) SQL capability 'function.tand' is unavailable for Firebird.
- `function.tanh` (Supported) Native-only TANH accepts 1 argument(s). Types and semantics follow the server.
- `function.text` (Rejected) SQL capability 'function.text' is unavailable for Firebird.
- `function.text_larger` (Rejected) SQL capability 'function.text_larger' is unavailable for Firebird.
- `function.text_smaller` (Rejected) SQL capability 'function.text_smaller' is unavailable for Firebird.
- `function.textlen` (Rejected) SQL capability 'function.textlen' is unavailable for Firebird.
- `function.time` (Rejected) SQL capability 'function.time' is unavailable for Firebird.
- `function.time_format` (Rejected) SQL capability 'function.time_format' is unavailable for Firebird.
- `function.time_larger` (Rejected) SQL capability 'function.time_larger' is unavailable for Firebird.
- `function.time_smaller` (Rejected) SQL capability 'function.time_smaller' is unavailable for Firebird.
- `function.time_to_sec` (Rejected) SQL capability 'function.time_to_sec' is unavailable for Firebird.
- `function.timediff` (Rejected) SQL capability 'function.timediff' is unavailable for Firebird.
- `function.timeofday` (Rejected) SQL capability 'function.timeofday' is unavailable for Firebird.
- `function.timestamp` (Rejected) SQL capability 'function.timestamp' is unavailable for Firebird.
- `function.timestamp_larger` (Rejected) SQL capability 'function.timestamp_larger' is unavailable for Firebird.
- `function.timestamp_smaller` (Rejected) SQL capability 'function.timestamp_smaller' is unavailable for Firebird.
- `function.timestamptz` (Rejected) SQL capability 'function.timestamptz' is unavailable for Firebird.
- `function.timestamptz_larger` (Rejected) SQL capability 'function.timestamptz_larger' is unavailable for Firebird.
- `function.timestamptz_smaller` (Rejected) SQL capability 'function.timestamptz_smaller' is unavailable for Firebird.
- `function.timetz_larger` (Rejected) SQL capability 'function.timetz_larger' is unavailable for Firebird.
- `function.timetz_smaller` (Rejected) SQL capability 'function.timetz_smaller' is unavailable for Firebird.
- `function.timezone` (Rejected) SQL capability 'function.timezone' is unavailable for Firebird.
- `function.to_ascii` (Rejected) SQL capability 'function.to_ascii' is unavailable for Firebird.
- `function.to_base64` (Rejected) SQL capability 'function.to_base64' is unavailable for Firebird.
- `function.to_bin` (Rejected) SQL capability 'function.to_bin' is unavailable for Firebird.
- `function.to_binary_double` (Rejected) SQL capability 'function.to_binary_double' is unavailable for Firebird.
- `function.to_binary_float` (Rejected) SQL capability 'function.to_binary_float' is unavailable for Firebird.
- `function.to_blob` (Rejected) SQL capability 'function.to_blob' is unavailable for Firebird.
- `function.to_boolean` (Rejected) SQL capability 'function.to_boolean' is unavailable for Firebird.
- `function.to_char` (Rejected) SQL capability 'function.to_char' is unavailable for Firebird.
- `function.to_clob` (Rejected) SQL capability 'function.to_clob' is unavailable for Firebird.
- `function.to_days` (Rejected) SQL capability 'function.to_days' is unavailable for Firebird.
- `function.to_dsinterval` (Rejected) SQL capability 'function.to_dsinterval' is unavailable for Firebird.
- `function.to_hex` (Rejected) SQL capability 'function.to_hex' is unavailable for Firebird.
- `function.to_json` (Rejected) SQL capability 'function.to_json' is unavailable for Firebird.
- `function.to_jsonb` (Rejected) SQL capability 'function.to_jsonb' is unavailable for Firebird.
- `function.to_multi_byte` (Rejected) SQL capability 'function.to_multi_byte' is unavailable for Firebird.
- `function.to_nchar` (Rejected) SQL capability 'function.to_nchar' is unavailable for Firebird.
- `function.to_nclob` (Rejected) SQL capability 'function.to_nclob' is unavailable for Firebird.
- `function.to_number` (Rejected) SQL capability 'function.to_number' is unavailable for Firebird.
- `function.to_oct` (Rejected) SQL capability 'function.to_oct' is unavailable for Firebird.
- `function.to_regclass` (Rejected) SQL capability 'function.to_regclass' is unavailable for Firebird.
- `function.to_regcollation` (Rejected) SQL capability 'function.to_regcollation' is unavailable for Firebird.
- `function.to_regnamespace` (Rejected) SQL capability 'function.to_regnamespace' is unavailable for Firebird.
- `function.to_regoper` (Rejected) SQL capability 'function.to_regoper' is unavailable for Firebird.
- `function.to_regoperator` (Rejected) SQL capability 'function.to_regoperator' is unavailable for Firebird.
- `function.to_regproc` (Rejected) SQL capability 'function.to_regproc' is unavailable for Firebird.
- `function.to_regprocedure` (Rejected) SQL capability 'function.to_regprocedure' is unavailable for Firebird.
- `function.to_regrole` (Rejected) SQL capability 'function.to_regrole' is unavailable for Firebird.
- `function.to_regtype` (Rejected) SQL capability 'function.to_regtype' is unavailable for Firebird.
- `function.to_regtypemod` (Rejected) SQL capability 'function.to_regtypemod' is unavailable for Firebird.
- `function.to_seconds` (Rejected) SQL capability 'function.to_seconds' is unavailable for Firebird.
- `function.to_single_byte` (Rejected) SQL capability 'function.to_single_byte' is unavailable for Firebird.
- `function.to_timestamp` (Rejected) SQL capability 'function.to_timestamp' is unavailable for Firebird.
- `function.to_timestamp_tz` (Rejected) SQL capability 'function.to_timestamp_tz' is unavailable for Firebird.
- `function.to_tsquery` (Rejected) SQL capability 'function.to_tsquery' is unavailable for Firebird.
- `function.to_tsvector` (Rejected) SQL capability 'function.to_tsvector' is unavailable for Firebird.
- `function.to_utc_timestamp_tz` (Rejected) SQL capability 'function.to_utc_timestamp_tz' is unavailable for Firebird.
- `function.to_yminterval` (Rejected) SQL capability 'function.to_yminterval' is unavailable for Firebird.
- `function.total` (Rejected) SQL capability 'function.total' is unavailable for Firebird.
- `function.total_changes` (Rejected) SQL capability 'function.total_changes' is unavailable for Firebird.
- `function.totalorder` (Supported) Native-only TOTALORDER accepts 2 argument(s). Types and semantics follow the server.
- `function.transaction_timestamp` (Rejected) SQL capability 'function.transaction_timestamp' is unavailable for Firebird.
- `function.translate` (Rejected) SQL capability 'function.translate' is unavailable for Firebird.
- `function.trim` (Supported) Core models TRIM as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.trim_array` (Rejected) SQL capability 'function.trim_array' is unavailable for Firebird.
- `function.trim_scale` (Rejected) SQL capability 'function.trim_scale' is unavailable for Firebird.
- `function.trunc` (Supported) Native-only TRUNC accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.ts_delete` (Rejected) SQL capability 'function.ts_delete' is unavailable for Firebird.
- `function.ts_headline` (Rejected) SQL capability 'function.ts_headline' is unavailable for Firebird.
- `function.ts_rank` (Rejected) SQL capability 'function.ts_rank' is unavailable for Firebird.
- `function.ts_rank_cd` (Rejected) SQL capability 'function.ts_rank_cd' is unavailable for Firebird.
- `function.tsmultirange` (Rejected) SQL capability 'function.tsmultirange' is unavailable for Firebird.
- `function.tsquery_phrase` (Rejected) SQL capability 'function.tsquery_phrase' is unavailable for Firebird.
- `function.tsrange` (Rejected) SQL capability 'function.tsrange' is unavailable for Firebird.
- `function.tsrange_subdiff` (Rejected) SQL capability 'function.tsrange_subdiff' is unavailable for Firebird.
- `function.tstzmultirange` (Rejected) SQL capability 'function.tstzmultirange' is unavailable for Firebird.
- `function.tstzrange` (Rejected) SQL capability 'function.tstzrange' is unavailable for Firebird.
- `function.tstzrange_subdiff` (Rejected) SQL capability 'function.tstzrange_subdiff' is unavailable for Firebird.
- `function.tsvector_to_array` (Rejected) SQL capability 'function.tsvector_to_array' is unavailable for Firebird.
- `function.txid_current_snapshot` (Rejected) SQL capability 'function.txid_current_snapshot' is unavailable for Firebird.
- `function.txid_snapshot_xmax` (Rejected) SQL capability 'function.txid_snapshot_xmax' is unavailable for Firebird.
- `function.txid_snapshot_xmin` (Rejected) SQL capability 'function.txid_snapshot_xmin' is unavailable for Firebird.
- `function.txid_visible_in_snapshot` (Rejected) SQL capability 'function.txid_visible_in_snapshot' is unavailable for Firebird.
- `function.typeof` (Rejected) SQL capability 'function.typeof' is unavailable for Firebird.
- `function.tz_offset` (Rejected) SQL capability 'function.tz_offset' is unavailable for Firebird.
- `function.ucase` (Rejected) SQL capability 'function.ucase' is unavailable for Firebird.
- `function.uncompress` (Rejected) SQL capability 'function.uncompress' is unavailable for Firebird.
- `function.uncompressed_length` (Rejected) SQL capability 'function.uncompressed_length' is unavailable for Firebird.
- `function.unhex` (Rejected) SQL capability 'function.unhex' is unavailable for Firebird.
- `function.unicode` (Rejected) SQL capability 'function.unicode' is unavailable for Firebird.
- `function.unicode_assigned` (Rejected) SQL capability 'function.unicode_assigned' is unavailable for Firebird.
- `function.unicode_char` (Supported) Native-only UNICODE_CHAR accepts 1 argument(s). Types and semantics follow the server.
- `function.unicode_val` (Supported) Native-only UNICODE_VAL accepts 1 argument(s). Types and semantics follow the server.
- `function.unicode_version` (Rejected) SQL capability 'function.unicode_version' is unavailable for Firebird.
- `function.unistr` (Rejected) SQL capability 'function.unistr' is unavailable for Firebird.
- `function.unistr_quote` (Rejected) SQL capability 'function.unistr_quote' is unavailable for Firebird.
- `function.unix_timestamp` (Rejected) SQL capability 'function.unix_timestamp' is unavailable for Firebird.
- `function.unixepoch` (Rejected) SQL capability 'function.unixepoch' is unavailable for Firebird.
- `function.unlikely` (Rejected) SQL capability 'function.unlikely' is unavailable for Firebird.
- `function.updatexml` (Rejected) SQL capability 'function.updatexml' is unavailable for Firebird.
- `function.upper` (Supported) Core models UPPER as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.upper_inc` (Rejected) SQL capability 'function.upper_inc' is unavailable for Firebird.
- `function.upper_inf` (Rejected) SQL capability 'function.upper_inf' is unavailable for Firebird.
- `function.userenv` (Rejected) SQL capability 'function.userenv' is unavailable for Firebird.
- `function.uuid` (Rejected) SQL capability 'function.uuid' is unavailable for Firebird.
- `function.uuid_extract_timestamp` (Rejected) SQL capability 'function.uuid_extract_timestamp' is unavailable for Firebird.
- `function.uuid_extract_version` (Rejected) SQL capability 'function.uuid_extract_version' is unavailable for Firebird.
- `function.uuid_short` (Rejected) SQL capability 'function.uuid_short' is unavailable for Firebird.
- `function.uuid_to_bin` (Rejected) SQL capability 'function.uuid_to_bin' is unavailable for Firebird.
- `function.uuid_to_char` (Supported) Native-only UUID_TO_CHAR accepts 1 argument(s). Types and semantics follow the server.
- `function.uuid_to_raw` (Rejected) SQL capability 'function.uuid_to_raw' is unavailable for Firebird.
- `function.validate_password_strength` (Rejected) SQL capability 'function.validate_password_strength' is unavailable for Firebird.
- `function.var` (Rejected) SQL capability 'function.var' is unavailable for Firebird.
- `function.var_pop` (Supported) Native-only VAR_POP accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.var_samp` (Supported) Native-only VAR_SAMP accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.variance` (Rejected) SQL capability 'function.variance' is unavailable for Firebird.
- `function.varp` (Rejected) SQL capability 'function.varp' is unavailable for Firebird.
- `function.vector` (Rejected) SQL capability 'function.vector' is unavailable for Firebird.
- `function.vector_dimension_count` (Rejected) SQL capability 'function.vector_dimension_count' is unavailable for Firebird.
- `function.vector_dimension_format` (Rejected) SQL capability 'function.vector_dimension_format' is unavailable for Firebird.
- `function.vector_distance` (Rejected) SQL capability 'function.vector_distance' is unavailable for Firebird.
- `function.vector_norm` (Rejected) SQL capability 'function.vector_norm' is unavailable for Firebird.
- `function.vector_serialize` (Rejected) SQL capability 'function.vector_serialize' is unavailable for Firebird.
- `function.version` (Rejected) SQL capability 'function.version' is unavailable for Firebird.
- `function.vsize` (Rejected) SQL capability 'function.vsize' is unavailable for Firebird.
- `function.websearch_to_tsquery` (Rejected) SQL capability 'function.websearch_to_tsquery' is unavailable for Firebird.
- `function.weekday` (Rejected) SQL capability 'function.weekday' is unavailable for Firebird.
- `function.weekofyear` (Rejected) SQL capability 'function.weekofyear' is unavailable for Firebird.
- `function.width` (Rejected) SQL capability 'function.width' is unavailable for Firebird.
- `function.width_bucket` (Rejected) SQL capability 'function.width_bucket' is unavailable for Firebird.
- `function.xid` (Rejected) SQL capability 'function.xid' is unavailable for Firebird.
- `function.xid8_larger` (Rejected) SQL capability 'function.xid8_larger' is unavailable for Firebird.
- `function.xid8_smaller` (Rejected) SQL capability 'function.xid8_smaller' is unavailable for Firebird.
- `function.xml` (Rejected) SQL capability 'function.xml' is unavailable for Firebird.
- `function.xml_is_well_formed` (Rejected) SQL capability 'function.xml_is_well_formed' is unavailable for Firebird.
- `function.xml_is_well_formed_content` (Rejected) SQL capability 'function.xml_is_well_formed_content' is unavailable for Firebird.
- `function.xml_is_well_formed_document` (Rejected) SQL capability 'function.xml_is_well_formed_document' is unavailable for Firebird.
- `function.xmlagg` (Rejected) SQL capability 'function.xmlagg' is unavailable for Firebird.
- `function.xmlcdata` (Rejected) SQL capability 'function.xmlcdata' is unavailable for Firebird.
- `function.xmlcomment` (Rejected) SQL capability 'function.xmlcomment' is unavailable for Firebird.
- `function.xmlconcat` (Rejected) SQL capability 'function.xmlconcat' is unavailable for Firebird.
- `function.xmltext` (Rejected) SQL capability 'function.xmltext' is unavailable for Firebird.
- `function.xpath` (Rejected) SQL capability 'function.xpath' is unavailable for Firebird.
- `function.xpath_exists` (Rejected) SQL capability 'function.xpath_exists' is unavailable for Firebird.
- `function.yearweek` (Rejected) SQL capability 'function.yearweek' is unavailable for Firebird.
- `function.zeroblob` (Rejected) SQL capability 'function.zeroblob' is unavailable for Firebird.
- `join.full` (Translated) FULL JOIN follows provider capability rules.
- `join.natural` (Rejected) SQL capability 'join.natural' requires explicit Firebird target ServerVersion 5.0+ and database SQL dialect 3 (DATABASE_SQL_DIALECT=3, CLIENT_SQL_DIALECT=3).
- `join.right` (Translated) RIGHT JOIN follows provider capability rules.
- `join.using` (Translated) Named-column JOIN ... USING is represented explicitly in the Core AST and emitted natively for PostgreSQL, MySQL, SQLite, Oracle, and Firebird.
- `json.extract` (Rejected) Portable JSON extraction is provider-gated.
- `json.operator.mysql_arrow` (Rejected) MySQL JSON -> source spelling is not valid for this provider.
- `json.operator.mysql_unquoted_arrow` (Rejected) MySQL 5.7.13+ source and target profiles preserve native JSON_UNQUOTE(JSON_EXTRACT(column, constant path)) text semantics; cross-provider lowering remains rejected.
- `json.operator.postgres_arrow` (Rejected) PostgreSQL JSON -> / ->> are provider-native typed operators and remain fail-closed for cross-provider targets.
- `json.path.array_index_extract` (Rejected) Array-index JSON extraction has no declared target contract for this provider.
- `json.path.simple` (Translated) Portable JSON paths require constant paths beginning at $. Simple property chains remain portable wherever the enclosing JSON operation is supported.
- `json.set` (Rejected) Portable JSON mutation is provider-gated. Array-index mutation remains fail-closed because missing/out-of-range update semantics differ across providers.
- `numeric.decimal_extended` (Rejected) Exact Firebird decimal values requiring precision above 18 remain fail-closed unless the target capability profile explicitly declares ServerVersion 4.0 or newer.
- `operator.ilike` (Rejected) Core preserves PostgreSQL ILIKE only for PostgreSQL targets.
- `operator.is_distinct_from` (Supported) Canonical null-safe distinct comparison is emitted with native IS [NOT] DISTINCT FROM syntax.
- `ordering.nulls` (Supported) NULLS FIRST/LAST is emitted natively.
- `ordering.ordinal` (Translated) Statement ORDER BY output positions are typed ordinals.
- `parameter.unbound` (Rejected) Unbound SQL parameters are rejected.
- `provider.source_profile` (Supported) Raw SQL compilation accepts a separate optional source runtime profile for session-dependent and version-dependent source semantics. The source profile provider must match the parsed source dialect and never authorizes target capabilities. MySQL source || is resolved as concatenation only when PIPES_AS_CONCAT or ANSI is explicitly declared; MySQL double-quoted identifiers are accepted only when ANSI_QUOTES or ANSI is explicitly declared. MySQL backslash-containing single-quoted strings and quoted identifiers use ordinary-character semantics only when NO_BACKSLASH_ESCAPES is explicitly declared; ANSI does not imply NO_BACKSLASH_ESCAPES. Under NO_BACKSLASH_ESCAPES, raw MySQL LIKE is accepted only when the source declares an explicit single-character ESCAPE clause; omitting that contract remains fail-closed rather than guessing pattern escape semantics. Raw SQL Server || source spelling remains fail-closed, including SQL Server 2025, until the Core source parser has an explicit T-SQL 17.x precedence/grammar contract. Raw SQLite RIGHT/FULL OUTER JOIN requires source ServerVersion 3.39+, raw SQLite ON CONFLICT UPSERT requires source ServerVersion 3.24+, raw SQLite RETURNING requires source ServerVersion 3.35+, and portable multi-row Firebird DSQL RETURNING requires source ServerVersion 5.0+. Absent or unrelated modes and versions remain fail-closed rather than guessing runtime semantics.
- `provider.target_profile` (Supported) Core accepts optional target runtime metadata including server version, compatibility level, session modes, and session settings. Undeclared target-profile-dependent capabilities remain fail-closed; SQL Server REGEXP_LIKE is enabled only by a declared target profile at compatibility level 170+, SQL Server canonical string concatenation requires runtime proof (ServerVersion 17.x with compatibility level 170+ emits native ||; ServerVersion 14.x+ or an explicit CONCAT_NULL_YIELDS_NULL=ON contract uses +), SQLite RIGHT/FULL OUTER JOIN requires ServerVersion 3.39+, SQLite deterministic ON CONFLICT UPSERT requires ServerVersion 3.24+, SQLite DML RETURNING requires ServerVersion 3.35+, portable multi-row Firebird DSQL RETURNING requires ServerVersion 5.0+, and conditional MySQL assured ON DUPLICATE KEY UPDATE lowering requires ServerVersion 8.0.19+ so Core can use proposed-row aliases instead of deprecated VALUES(column).
- `provider.unique_key_metadata` (Supported) Provider metadata readers inventory PRIMARY and UNIQUE conflict sources across PostgreSQL, MySQL, SQLite, SQL Server, Oracle, and Firebird. Simple enforced full-column keys are distinguishable from partial, expression/computed, prefix, disabled/invalid, or otherwise richer key shapes, and richer enforced keys remain visible instead of being filtered out. This metadata is an assurance prerequisite only; it does not by itself authorize a SQL lowering.
- `regex.match` (Rejected) Regex matching is rejected because no reliable native equivalent is declared.
- `select.apply_join` (Rejected) SQL capability 'select.apply_join' has no proven native syntax for Firebird.
- `select.basic` (Translated) SELECT/WHERE/GROUP BY/HAVING/ORDER BY and JOIN are represented structurally.
- `select.cte_definition_local` (Rejected) Firebird CTE-definition-local WITH remains fail-closed until a target-profile contract is modeled and integration-tested.
- `select.cte_derived` (Rejected) Nested CTE form remains fail-closed.
- `select.cte_scalar_root` (Rejected) Nested CTE form remains fail-closed.
- `select.cte_scope` (Rejected) For PostgreSQL, MySQL, and SQLite scalar/EXISTS root CTE set queries, Core preserves correlated outer scope for outer ORDER BY/LIMIT/OFFSET when ORDER BY references only combined output names or output ordinals. Richer set-result ORDER BY expressions remain fail-closed because removing the generated _set wrapper is not yet proven scope- and ordering-equivalent for those expressions. Provider-specific nested-WITH support is declared separately by select.cte_derived, select.cte_set_branch, select.cte_scalar_root, and select.cte_definition_local.
- `select.cte_set` (Translated) Root CTEs and set operations are represented structurally.
- `select.cte_set_branch` (Rejected) Nested CTE form remains fail-closed.
- `select.distinct_on` (Rejected) PostgreSQL first-row-per-group DISTINCT ON semantics have no proven cross-provider lowering and remain fail-closed.
- `select.fetch_percent` (Rejected) SQL capability 'select.fetch_percent' has no proven native or semantics-preserving lowering for Firebird.
- `select.fetch_with_ties` (Rejected) SQL capability 'select.fetch_with_ties' has no proven native or semantics-preserving lowering for Firebird.
- `select.lateral_derived` (Rejected) SQL capability 'select.lateral_derived' requires explicit Firebird target ServerVersion 4.0+.
- `select.pivot` (Rejected) PIVOT and UNPIVOT are native only to SQL Server and Oracle.
- `select.recursive_cte` (Rejected) WITH RECURSIVE requires an explicit target ServerVersion; minimum proven version is 2.1.
- `select.row_limit` (Translated) Structured Core row-count limits are translated to provider-native target syntax. Raw LIMIT spelling is accepted only for PostgreSQL, MySQL, and SQLite source dialects. PostgreSQL LIMIT ALL is canonicalized to no row-count limit, including LIMIT ALL OFFSET n where only the offset remains; MySQL and SQLite reject LIMIT ALL. MySQL and SQLite additionally accept native LIMIT offset,row_count and canonicalize the first integer to OFFSET and the second to LIMIT; PostgreSQL comma-form LIMIT is rejected. Raw bare OFFSET remains valid PostgreSQL syntax; MySQL and SQLite accept OFFSET only after LIMIT, and comma-form LIMIT cannot be combined with a separate OFFSET clause. PostgreSQL, Oracle, and Firebird raw source may use the modeled SQL-standard integer OFFSET ... ROW(S) and FETCH FIRST/NEXT ... ROW(S) ONLY forms, including FETCH without OFFSET; PostgreSQL may omit ROW/ROWS after OFFSET and may omit the FETCH count, which canonicalizes to one row. Explicit LIMIT and FETCH clauses remain mutually exclusive at the raw source boundary, including LIMIT ALL, matching PostgreSQL's alternative-syntax grammar. SQL Server raw OFFSET/FETCH requires statement-level ORDER BY, FETCH requires a preceding OFFSET, and TOP cannot share the same query scope. Oracle FETCH ... PERCENT is modeled separately by select.fetch_percent as a typed native percentage; percentage expressions beyond numeric literals and non-integer row-count expressions remain fail-closed. FETCH ... WITH TIES is modeled separately by select.fetch_with_ties because its result cardinality can exceed the FETCH count.
- `select.singleton` (Translated) SELECT without FROM preserves singleton-row semantics.
- `select.tablesample` (Rejected) Table sampling is not supported for Firebird.
- `select.unpivot` (Rejected) PIVOT and UNPIVOT are native only to SQL Server and Oracle.
- `set.except_all` (Rejected) Duplicate-preserving EXCEPT ALL remains fail-closed for this target provider until a provider/version-specific semantic contract is declared.
- `set.intersect_all` (Rejected) Duplicate-preserving INTERSECT ALL remains fail-closed for this target provider until a provider/version-specific semantic contract is declared.
- `temporal.current_keywords` (Supported) CURRENT_DATE/TIME/TIMESTAMP use provider translation where required.
- `temporal.date_arithmetic` (Translated) Date-add units DAY, WEEK, MONTH, QUARTER, YEAR, HOUR, MINUTE, and SECOND are typed in the closed F# AST. PostgreSQL, MySQL, SQL Server, and Firebird have declared lowering for all eight units. Oracle and SQLite currently admit DAY, WEEK, HOUR, MINUTE, and SECOND only; MONTH, QUARTER, and YEAR remain fail-closed because Oracle YEAR-TO-MONTH interval arithmetic can reject invalid rollover dates while SQLite defaults to ceiling rollover and its semantics-preserving floor modifier requires a separately proven SQLite 3.46+ target profile. Raw source grammar includes SQL Server/Firebird DATEADD, MySQL TIMESTAMPADD, SQL Server DATEPART, PostgreSQL DATE_PART, and the existing DATEDIFF families. Cross-provider non-DAY date difference remains fail-closed because provider boundary-counting semantics are not proven equivalent.
- `temporal.date_format` (Rejected) Date formatting uses declared provider lowering.
- `temporal.date_only` (Rejected) MySQL DATE(expr) cross-dialect lowering remains fail-closed because untyped string coercion semantics are not proven equivalent.
- `temporal.date_part.clock` (Supported) HOUR, MINUTE, and SECOND are represented canonically. PostgreSQL, MySQL, SQL Server, SQLite, and Firebird have declared target lowering; Firebird uses native EXTRACT with a TIME cast to preserve clock values up to native fractional-second precision. Oracle remains target-gated until operand temporal-type semantics are proven.
- `temporal.date_part.day_of_year` (Supported) PostgreSQL DOY is one-based (1..366); Firebird YEARDAY is zero-based (0..365). Firebird/PostgreSQL cross-targets use bounded SMALLINT +1/-1, while MySQL DAYOFYEAR, SQLite integer-cast STRFTIME('%j') and SQL Server DATEPART(DAYOFYEAR, CAST(value AS DATE)) preserve the source meaning (subtracting one for YEARDAY). Oracle uses TO_NUMBER(TO_CHAR(CAST(value AS DATE), 'DDD', 'NLS_CALENDAR=Gregorian')), subtracting one for YEARDAY. The date operand is emitted once; source grammar remains unchanged.
- `temporal.date_part.iso_week` (Supported) PostgreSQL and Firebird EXTRACT(WEEK), PostgreSQL DATE_PART('week', value), and SQL Server DATEPART(ISO_WEEK/ISOWK/ISOWW, value) use ISO-8601 Monday-first weeks 1..53. MySQL target emits WEEK(date,3), never session-default WEEK; SQLite derives the ordinal week number from the ISO week's Thursday via integer CAST and division, without SQLite 3.46+ %V. SQL Server target uses DATEPART(ISO_WEEK, CAST(value AS DATE)), independent of DATEFIRST for date-valued operands. Oracle target uses TO_NUMBER(TO_CHAR(CAST(value AS DATE), 'IW')) for date-valued operands. Session-dependent SQL Server DATEPART(WEEK/WK/WW), unproven WEEK source functions and other source EXTRACT(WEEK) spellings remain rejected.
- `temporal.date_part.iso_weekday` (Supported) PostgreSQL ISODOW counts Monday=1 through Sunday=7. MySQL WEEKDAY is Monday=0 and lowers with +1; SQLite STRFTIME('%w') is Sunday=0 and lowers with integer modulo +1; Firebird WEEKDAY is Sunday=0 and lowers with MOD(WEEKDAY+6,7)+1 as SMALLINT. SQL Server derives Monday-one numbering from DATEDIFF against 1900-01-01 using normalized modulo, independent of DATEFIRST. Oracle derives Monday-one numbering from Gregorian TRUNC and normalized MOD against DATE '1900-01-01'. Non-PostgreSQL ISODOW source syntax remains rejected.
- `temporal.date_part.iso_year` (Rejected) PostgreSQL ISOYEAR is the ISO-8601 week-year, which can differ from calendar YEAR near New Year. MySQL uses YEARWEEK(date,3) DIV 100; SQLite derives the year from the week's Thursday with DATE(...,'-3 days','weekday 4') and casts STRFTIME('%Y') to integer without requiring SQLite 3.46. SQL Server 16.0+ with an explicit target profile derives the Thursday via DATEADD(day,3,DATETRUNC(iso_week,CAST(value AS DATE))); date-valued operands preserve ISO year independently of DATEFIRST. Firebird 5.0+ with an explicit target profile derives the Thursday via nonnegative day offsets from Monday 0001-01-01, integer division by seven, and DATEADD. Oracle uses EXTRACT(YEAR FROM (TRUNC(CAST(value AS DATE),'IW') + 3)) for date-valued operands independent of NLS_CALENDAR. These lowerings emit the date operand once. Missing or older SQL Server and Firebird profiles and non-PostgreSQL ISOYEAR source syntax remain rejected.
- `temporal.date_part.postgres_extended` (Rejected) PostgreSQL-native EXTRACT includes DOW, DOY, ISODOW, ISOYEAR, WEEK, EPOCH, CENTURY, DECADE, MILLENNIUM, JULIAN, MILLISECONDS, MICROSECONDS, TIMEZONE, TIMEZONE_HOUR, and TIMEZONE_MINUTE. Firebird has separately proven WEEK, DOW, ISODOW, DOY and versioned ISOYEAR mappings; MySQL/SQLite have separate WEEK, ISODOW and ISOYEAR target mappings; this aggregate stays rejected outside PostgreSQL because other extended fields have no proven lowering.
- `temporal.date_part.quarter` (Supported) QUARTER is represented canonically. PostgreSQL emits native EXTRACT; MySQL and SQL Server use native quarter/datepart semantics; SQLite derives it from the numeric month; Firebird derives it from EXTRACT(MONTH) with integer arithmetic and a SMALLINT cast (no Firebird 5 dependency). Oracle uses CEIL(EXTRACT(MONTH FROM CAST(value AS DATE)) / 3) for date-valued operands, independent of NLS_CALENDAR; Oracle source EXTRACT(QUARTER) remains rejected.
- `temporal.date_part.sunday_zero_weekday` (Supported) PostgreSQL DOW and Firebird native WEEKDAY number Sunday=0 through Saturday=6. MySQL DAYOFWEEK is Sunday=1 and lowers with -1; SQLite STRFTIME('%w') is Sunday=0 but needs an INTEGER cast. SQL Server derives Sunday-zero numbering from DATEDIFF against 1900-01-07 using normalized modulo. Oracle derives Sunday-zero numbering from Gregorian TRUNC and normalized MOD against DATE '1900-01-07'. MySQL/Oracle source EXTRACT(DOW ...) remains invalid.
- `temporal.formatted_parse` (Rejected) Formatted parse uses declared provider lowering.
- `temporal.offset_timestamp` (Rejected) Firebird offset timestamps require an explicit target capability profile with ServerVersion 4.0 or newer.
- `temporal.standalone_time` (Translated) Standalone TIME follows provider type capability.
- `temporal.typed_literals` (Translated) Structured Core DATE, TIME, and TIMESTAMP values are represented as typed temporal values and bound as provider parameters. Raw typed-literal spelling is source-profiled before AST canonicalization: PostgreSQL accepts DATE, TIME, TIMESTAMP, TIMESTAMP WITH TIME ZONE, and TIMESTAMP WITHOUT TIME ZONE; TIME WITH TIME ZONE remains fail-closed because the Core scalar model has no offset-time representation. MySQL accepts the basic forms (DATE/TIME/TIMESTAMP) but not WITH/WITHOUT TIME ZONE qualifiers; SQLite rejects ANSI typed-literal spelling; Oracle accepts DATE and TIMESTAMP basic spelling but not standalone TIME or the Core TIMESTAMP WITH/WITHOUT TIME ZONE spelling; Firebird accepts basic DATE/TIME/TIMESTAMP spelling, with zone information carried inside the literal value rather than a WITH/WITHOUT TIME ZONE type qualifier; SQL Server rejects ANSI typed-literal spelling and uses string values with CAST/CONVERT instead.
- `transaction.savepoint` (Supported) Static savepoint analysis with provider-specific transaction boundaries. SQL Server uses SAVE TRANSACTION.
- `window.basic` (Translated) OVER with PARTITION BY and ORDER BY is represented structurally.
- `window.exclude` (Rejected) SQL capability 'window.exclude' has no proven frame-exclusion semantics for this provider.
- `window.frame` (Translated) ROWS/RANGE frames are represented structurally.
- `window.groups` (Rejected) SQL capability 'window.groups' has no proven native peer-frame semantics for this provider.
- `window.null_treatment` (Rejected) SQL capability 'window.null_treatment' is not proven for target provider Firebird.
- `window.null_treatment.first_last` (Rejected) SQL capability 'window.null_treatment' is not proven for target provider Firebird.
- `window.null_treatment.ignore` (Rejected) SQL capability 'window.null_treatment' is not proven for target provider Firebird.
- `window.range_offset` (Supported) Core permits numeric RANGE offsets except on SQL Server. Frame and ordering validation still apply.

## MsSqlServer

- `aggregate.filtered_count` (Translated) COUNT(*) and COUNT(direct local column) FILTER from an admissible source lower to MySQL COUNT(CASE WHEN predicate THEN value END) or SQL Server 64-bit COUNT_BIG(CASE WHEN predicate THEN value END). DISTINCT direct-column COUNT is separately proven by aggregate.filtered_distinct_count; SUM, computed operands and unbounded predicates remain fail-closed.
- `aggregate.filtered_distinct_count` (Translated) COUNT(DISTINCT direct local column) FILTER with bounded local predicates lowers to COUNT(DISTINCT CASE WHEN ... THEN column END) on MySQL and 64-bit COUNT_BIG(DISTINCT CASE WHEN ... THEN column END) on SQL Server. DISTINCT window aggregates, computed/volatile expressions, multiple DISTINCT operands, unbounded predicates and raw MySQL/SQL Server FILTER source grammar remain rejected.
- `aggregate.string` (Translated) String aggregation lowers to provider-native syntax.
- `aggregate.string.dynamic_separator` (Rejected) Dynamic aggregate separators remain fail-closed.
- `aggregate.string.ordering` (Rejected) SQL Server ordered STRING_AGG remains fail-closed unless the target capability profile explicitly declares ServerVersion 14.0+ and CompatibilityLevel 110+.
- `ddl.truncate_table` (Supported) Destructive same-provider TRUNCATE TABLE requires one qualified table and independent live validation.
- `dml.advanced` (Rejected) Portable column-only DML RETURNING is tracked separately by dml.returning_output, deterministic explicit-target INSERT conflict handling by dml.upsert_merge, and metadata-assured single-row SQL Server MERGE by dml.merge.single_row. general MERGE with multi-row/table/query sources, Oracle MERGE, cross-provider MERGE lowering, MySQL any-unique-key ON DUPLICATE KEY lowering without a sole-enforced-key equivalence proof, and conflict-update predicates/functions/subqueries remain outside the proven contract.
- `dml.basic` (Translated) INSERT VALUES, UPDATE, and DELETE use the structured DML path.
- `dml.conflict_do_nothing_any` (Rejected) Targetless ON CONFLICT DO NOTHING is available only for native PostgreSQL and version-proven SQLite; other providers remain fail-closed.
- `dml.delete.using` (Translated) PostgreSQL/Oracle joined-delete semantics lower to SQL Server DELETE target FROM table_source by restating the target in the Transact-SQL FROM list. SQL Server native DELETE ... FROM source grammar is represented by the same closed AST.
- `dml.insert_implicit_columns` (Supported) INSERT INTO table VALUES (...) and INSERT INTO table SELECT ... without an explicit target-column list are preserved only for same-provider native compilation. Core validates uniform implicit VALUES row width but does not guess target-table column order or source/target width for implicit INSERT ... SELECT, leaving the native provider to validate its own schema contract. Cross-provider translation and conflict handling without explicit target columns remain fail-closed.
- `dml.insert_select` (Translated) INSERT SELECT is supported for statically-known source width.
- `dml.insert_select.cte_scope` (Translated) Statement-root CTE INSERT SELECT placement is provider-aware.
- `dml.merge.single_row` (Rejected) SQL Server has a conditional native MERGE path for one explicit USING (VALUES (...)) source row. The closed Core model admits at most one WHEN MATCHED action (UPDATE SET or DELETE) and one WHEN NOT MATCHED INSERT action. ON must be an AND-conjunction of target-alias = source-alias equality terms whose target columns exactly match a metadata-assured UNIQUE or PRIMARY KEY supplied through DmlConflictTargetAssurance. Source literals remain parameterized. The default matrix is Rejected because it has no per-statement key assurance; multi-row/table/query sources, richer action predicates/expressions, OUTPUT, cross-provider lowering, and typed approval execution remain fail-closed.
- `dml.nested_cte_scope` (Rejected) Nested DML CTE scope remains fail-closed.
- `dml.returning.expression` (Rejected) Rich RETURNING expressions remain fail-closed for this target provider.
- `dml.returning_output` (Rejected) SQL Server OUTPUT without INTO is conditionally available for same-provider compilation when SqlPlanValidationContext carries metadata-backed DmlResultRowAssurance.NoEnabledTriggers for the exact target table and DML operation. The default matrix remains Rejected because it has no per-statement assurance input; cross-provider OUTPUT/RETURNING lowering remains fail-closed because SQL Server exposes the pre-trigger row image.
- `dml.target_alias` (Rejected) DML target aliases remain target-gated until an equivalent provider-specific mutation alias contract is declared.
- `dml.update.boolean_assignment` (Rejected) Boolean UPDATE assignment follows scalar-boolean capability.
- `dml.update.from` (Supported) SQL Server UPDATE <object> SET ... FROM <table_source> is preserved natively for source=target SQL Server when no Core target alias is present. Cross-provider UPDATE ... FROM remains fail-closed because duplicate-match and target-row selection semantics are not proven equivalent.
- `dml.update_expression` (Translated) UPDATE SET accepts structured scalar expressions.
- `dml.upsert_merge` (Rejected) SQL Server upsert remains Rejected by default because the capability matrix has no statement-level target-key assurance. A conditional native single-row MERGE path now exists: USING (VALUES (...)) fixes source cardinality at one row, and DmlConflictTargetAssurance must prove the complete target UNIQUE or PRIMARY KEY used by the ON equality conjunction. General multi-row MERGE, action predicates, richer expressions, OUTPUT, and typed approval execution remain fail-closed.
- `expression.arithmetic` (Translated) Arithmetic operators are preserved structurally.
- `expression.boolean_literal_source` (Translated) Structured Core boolean values remain canonical. Raw SQL Server source rejects bare TRUE/FALSE before AST canonicalization because T-SQL bit constants use 0/1 and Core does not reinterpret those bare tokens as identifiers; quoted identifiers and numeric bit predicates remain available.
- `expression.boolean_select` (Rejected) Boolean projection follows provider scalar-boolean capability.
- `expression.cast` (Translated) Standard CAST input is parsed into the closed algebraic SqlType model before normalization. Source spelling is retained for same-provider rendering. Cross-provider lowering uses typed semantics. Provider-native types carry explicit source-provider identity and fail closed at TargetCapability when no equivalent target type is proven. Raw PostgreSQL :: cast spelling remains source-dialect gated and is accepted only when the declared source dialect is PostgreSQL.
- `expression.concat` (Rejected) SQL Server concatenation is fail-closed without runtime proof: declare ServerVersion 14.0+ or CONCAT_NULL_YIELDS_NULL=ON; ServerVersion 17.0+ with CompatibilityLevel 170+ can emit native ANSI ||.
- `expression.filter` (Rejected) Aggregate FILTER has no declared portable target contract for MsSqlServer.
- `expression.interval` (Rejected) PostgreSQL-style INTERVAL 'literal' has no declared target equivalent for this provider. Raw SQL that parses into this Core interval-literal shape is also rejected when the declared source dialect is non-PostgreSQL; provider-native interval forms such as MySQL INTERVAL expr unit require a separate structured translation contract.
- `expression.like_escape` (Translated) Explicit single-character literal LIKE ESCAPE is represented structurally and emitted for all target providers while the pattern remains parameterized. Dynamic, empty, multi-character, and control-character escape specifications fail-closed. MySQL NO_BACKSLASH_ESCAPES source requires the explicit escape contract for raw LIKE; target rendering does not rely on provider-default escape semantics.
- `expression.modulo` (Supported) Native modulo operator is supported.
- `expression.unary_numeric` (Translated) Unary numeric +expr and -expr are represented structurally for non-literal operands across all providers; signed numeric literals preserve their existing literal representation. Unary plus is normalized as an identity operation and unary minus is emitted natively.
- `function.abbrev` (Rejected) SQL capability 'function.abbrev' is unavailable for MsSqlServer.
- `function.abs` (Supported) Core models ABS as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.acos` (Supported) Core models ACOS as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.acosd` (Rejected) SQL capability 'function.acosd' is unavailable for MsSqlServer.
- `function.acosh` (Rejected) SQL capability 'function.acosh' is unavailable for MsSqlServer.
- `function.add_months` (Rejected) SQL capability 'function.add_months' is unavailable for MsSqlServer.
- `function.adddate` (Rejected) SQL capability 'function.adddate' is unavailable for MsSqlServer.
- `function.addtime` (Rejected) SQL capability 'function.addtime' is unavailable for MsSqlServer.
- `function.aes_decrypt` (Rejected) SQL capability 'function.aes_decrypt' is unavailable for MsSqlServer.
- `function.aes_encrypt` (Rejected) SQL capability 'function.aes_encrypt' is unavailable for MsSqlServer.
- `function.age` (Rejected) SQL capability 'function.age' is unavailable for MsSqlServer.
- `function.any_value` (Rejected) SQL capability 'function.any_value' is unavailable for MsSqlServer.
- `function.approx_count_distinct` (Rejected) SQL capability 'function.approx_count_distinct' is unavailable for MsSqlServer.
- `function.approx_median` (Rejected) SQL capability 'function.approx_median' is unavailable for MsSqlServer.
- `function.area` (Rejected) SQL capability 'function.area' is unavailable for MsSqlServer.
- `function.array_agg` (Rejected) SQL capability 'function.array_agg' is unavailable for MsSqlServer.
- `function.array_append` (Rejected) SQL capability 'function.array_append' is unavailable for MsSqlServer.
- `function.array_cat` (Rejected) SQL capability 'function.array_cat' is unavailable for MsSqlServer.
- `function.array_dims` (Rejected) SQL capability 'function.array_dims' is unavailable for MsSqlServer.
- `function.array_fill` (Rejected) SQL capability 'function.array_fill' is unavailable for MsSqlServer.
- `function.array_larger` (Rejected) SQL capability 'function.array_larger' is unavailable for MsSqlServer.
- `function.array_length` (Rejected) SQL capability 'function.array_length' is unavailable for MsSqlServer.
- `function.array_lower` (Rejected) SQL capability 'function.array_lower' is unavailable for MsSqlServer.
- `function.array_ndims` (Rejected) SQL capability 'function.array_ndims' is unavailable for MsSqlServer.
- `function.array_position` (Rejected) SQL capability 'function.array_position' is unavailable for MsSqlServer.
- `function.array_positions` (Rejected) SQL capability 'function.array_positions' is unavailable for MsSqlServer.
- `function.array_prepend` (Rejected) SQL capability 'function.array_prepend' is unavailable for MsSqlServer.
- `function.array_remove` (Rejected) SQL capability 'function.array_remove' is unavailable for MsSqlServer.
- `function.array_replace` (Rejected) SQL capability 'function.array_replace' is unavailable for MsSqlServer.
- `function.array_sample` (Rejected) SQL capability 'function.array_sample' is unavailable for MsSqlServer.
- `function.array_shuffle` (Rejected) SQL capability 'function.array_shuffle' is unavailable for MsSqlServer.
- `function.array_smaller` (Rejected) SQL capability 'function.array_smaller' is unavailable for MsSqlServer.
- `function.array_to_json` (Rejected) SQL capability 'function.array_to_json' is unavailable for MsSqlServer.
- `function.array_to_string` (Rejected) SQL capability 'function.array_to_string' is unavailable for MsSqlServer.
- `function.array_to_tsvector` (Rejected) SQL capability 'function.array_to_tsvector' is unavailable for MsSqlServer.
- `function.array_upper` (Rejected) SQL capability 'function.array_upper' is unavailable for MsSqlServer.
- `function.ascii` (Supported) Native-only ASCII accepts 1 argument(s). Types and semantics follow the server.
- `function.ascii_char` (Rejected) SQL capability 'function.ascii_char' is unavailable for MsSqlServer.
- `function.ascii_val` (Rejected) SQL capability 'function.ascii_val' is unavailable for MsSqlServer.
- `function.asciistr` (Rejected) SQL capability 'function.asciistr' is unavailable for MsSqlServer.
- `function.asin` (Supported) Core models ASIN as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.asind` (Rejected) SQL capability 'function.asind' is unavailable for MsSqlServer.
- `function.asinh` (Rejected) SQL capability 'function.asinh' is unavailable for MsSqlServer.
- `function.atan` (Supported) Core models ATAN as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.atan2` (Rejected) SQL capability 'function.atan2' is unavailable for MsSqlServer.
- `function.atan2d` (Rejected) SQL capability 'function.atan2d' is unavailable for MsSqlServer.
- `function.atand` (Rejected) SQL capability 'function.atand' is unavailable for MsSqlServer.
- `function.atanh` (Rejected) SQL capability 'function.atanh' is unavailable for MsSqlServer.
- `function.atn2` (Supported) Native-only ATN2 accepts 2 argument(s). Types and semantics follow the server.
- `function.avg` (Supported) Core models AVG as a Aggregate function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.base64_decode` (Rejected) SQL capability 'function.base64_decode' is unavailable for MsSqlServer.
- `function.base64_encode` (Rejected) SQL capability 'function.base64_encode' is unavailable for MsSqlServer.
- `function.bin` (Rejected) SQL capability 'function.bin' is unavailable for MsSqlServer.
- `function.bin_and` (Rejected) SQL capability 'function.bin_and' is unavailable for MsSqlServer.
- `function.bin_not` (Rejected) SQL capability 'function.bin_not' is unavailable for MsSqlServer.
- `function.bin_or` (Rejected) SQL capability 'function.bin_or' is unavailable for MsSqlServer.
- `function.bin_shl` (Rejected) SQL capability 'function.bin_shl' is unavailable for MsSqlServer.
- `function.bin_shl_rot` (Rejected) SQL capability 'function.bin_shl_rot' is unavailable for MsSqlServer.
- `function.bin_shr` (Rejected) SQL capability 'function.bin_shr' is unavailable for MsSqlServer.
- `function.bin_shr_rot` (Rejected) SQL capability 'function.bin_shr_rot' is unavailable for MsSqlServer.
- `function.bin_to_num` (Rejected) SQL capability 'function.bin_to_num' is unavailable for MsSqlServer.
- `function.bin_to_uuid` (Rejected) SQL capability 'function.bin_to_uuid' is unavailable for MsSqlServer.
- `function.bin_xor` (Rejected) SQL capability 'function.bin_xor' is unavailable for MsSqlServer.
- `function.bit` (Rejected) SQL capability 'function.bit' is unavailable for MsSqlServer.
- `function.bit_and` (Rejected) SQL capability 'function.bit_and' is unavailable for MsSqlServer.
- `function.bit_and_agg` (Rejected) SQL capability 'function.bit_and_agg' is unavailable for MsSqlServer.
- `function.bit_count` (Rejected) SQL capability 'function.bit_count' requires SQL Server 2022+.
- `function.bit_length` (Rejected) SQL capability 'function.bit_length' is unavailable for MsSqlServer.
- `function.bit_or` (Rejected) SQL capability 'function.bit_or' is unavailable for MsSqlServer.
- `function.bit_or_agg` (Rejected) SQL capability 'function.bit_or_agg' is unavailable for MsSqlServer.
- `function.bit_xor` (Rejected) SQL capability 'function.bit_xor' is unavailable for MsSqlServer.
- `function.bit_xor_agg` (Rejected) SQL capability 'function.bit_xor_agg' is unavailable for MsSqlServer.
- `function.bitand` (Rejected) SQL capability 'function.bitand' is unavailable for MsSqlServer.
- `function.bitmap_bit_position` (Rejected) SQL capability 'function.bitmap_bit_position' is unavailable for MsSqlServer.
- `function.bitmap_bucket_number` (Rejected) SQL capability 'function.bitmap_bucket_number' is unavailable for MsSqlServer.
- `function.bitor` (Rejected) SQL capability 'function.bitor' is unavailable for MsSqlServer.
- `function.bitxor` (Rejected) SQL capability 'function.bitxor' is unavailable for MsSqlServer.
- `function.blob_append` (Rejected) SQL capability 'function.blob_append' is unavailable for MsSqlServer.
- `function.bool` (Rejected) SQL capability 'function.bool' is unavailable for MsSqlServer.
- `function.bool_and` (Rejected) SQL capability 'function.bool_and' is unavailable for MsSqlServer.
- `function.bool_or` (Rejected) SQL capability 'function.bool_or' is unavailable for MsSqlServer.
- `function.bound_box` (Rejected) SQL capability 'function.bound_box' is unavailable for MsSqlServer.
- `function.box` (Rejected) SQL capability 'function.box' is unavailable for MsSqlServer.
- `function.bpchar_larger` (Rejected) SQL capability 'function.bpchar_larger' is unavailable for MsSqlServer.
- `function.bpchar_smaller` (Rejected) SQL capability 'function.bpchar_smaller' is unavailable for MsSqlServer.
- `function.broadcast` (Rejected) SQL capability 'function.broadcast' is unavailable for MsSqlServer.
- `function.btrim` (Rejected) SQL capability 'function.btrim' is unavailable for MsSqlServer.
- `function.cardinality` (Rejected) SQL capability 'function.cardinality' is unavailable for MsSqlServer.
- `function.cashlarger` (Rejected) SQL capability 'function.cashlarger' is unavailable for MsSqlServer.
- `function.cashsmaller` (Rejected) SQL capability 'function.cashsmaller' is unavailable for MsSqlServer.
- `function.cbrt` (Rejected) SQL capability 'function.cbrt' is unavailable for MsSqlServer.
- `function.center` (Rejected) SQL capability 'function.center' is unavailable for MsSqlServer.
- `function.changes` (Rejected) SQL capability 'function.changes' is unavailable for MsSqlServer.
- `function.char` (Supported) Native-only CHAR accepts 1 argument(s). Types and semantics follow the server.
- `function.char_to_uuid` (Rejected) SQL capability 'function.char_to_uuid' is unavailable for MsSqlServer.
- `function.chartorowid` (Rejected) SQL capability 'function.chartorowid' is unavailable for MsSqlServer.
- `function.chr` (Rejected) SQL capability 'function.chr' is unavailable for MsSqlServer.
- `function.cidr` (Rejected) SQL capability 'function.cidr' is unavailable for MsSqlServer.
- `function.circle` (Rejected) SQL capability 'function.circle' is unavailable for MsSqlServer.
- `function.clock_timestamp` (Rejected) SQL capability 'function.clock_timestamp' is unavailable for MsSqlServer.
- `function.coalesce` (Supported) Core models COALESCE with at least two arguments. Type coercion follows the target.
- `function.coercibility` (Rejected) SQL capability 'function.coercibility' is unavailable for MsSqlServer.
- `function.col_description` (Rejected) SQL capability 'function.col_description' is unavailable for MsSqlServer.
- `function.collation` (Rejected) SQL capability 'function.collation' is unavailable for MsSqlServer.
- `function.compare_decfloat` (Rejected) SQL capability 'function.compare_decfloat' is unavailable for MsSqlServer.
- `function.compose` (Rejected) SQL capability 'function.compose' is unavailable for MsSqlServer.
- `function.compress` (Rejected) SQL capability 'function.compress' is unavailable for MsSqlServer.
- `function.con_dbid_to_id` (Rejected) SQL capability 'function.con_dbid_to_id' is unavailable for MsSqlServer.
- `function.con_guid_to_id` (Rejected) SQL capability 'function.con_guid_to_id' is unavailable for MsSqlServer.
- `function.con_id_to_con_name` (Rejected) SQL capability 'function.con_id_to_con_name' is unavailable for MsSqlServer.
- `function.con_id_to_dbid` (Rejected) SQL capability 'function.con_id_to_dbid' is unavailable for MsSqlServer.
- `function.con_id_to_guid` (Rejected) SQL capability 'function.con_id_to_guid' is unavailable for MsSqlServer.
- `function.con_id_to_uid` (Rejected) SQL capability 'function.con_id_to_uid' is unavailable for MsSqlServer.
- `function.con_name_to_id` (Rejected) SQL capability 'function.con_name_to_id' is unavailable for MsSqlServer.
- `function.con_uid_to_id` (Rejected) SQL capability 'function.con_uid_to_id' is unavailable for MsSqlServer.
- `function.concat` (Supported) Native-only CONCAT accepts 2 to 254 argument(s). Types and semantics follow the server.
- `function.concat_ws` (Supported) Native-only CONCAT_WS accepts 3 to 254 argument(s). Types and semantics follow the server.
- `function.connection_id` (Rejected) SQL capability 'function.connection_id' is unavailable for MsSqlServer.
- `function.conv` (Rejected) SQL capability 'function.conv' is unavailable for MsSqlServer.
- `function.convert` (Rejected) SQL capability 'function.convert' is unavailable for MsSqlServer.
- `function.convert_from` (Rejected) SQL capability 'function.convert_from' is unavailable for MsSqlServer.
- `function.convert_to` (Rejected) SQL capability 'function.convert_to' is unavailable for MsSqlServer.
- `function.convert_tz` (Rejected) SQL capability 'function.convert_tz' is unavailable for MsSqlServer.
- `function.corr` (Rejected) SQL capability 'function.corr' is unavailable for MsSqlServer.
- `function.cos` (Supported) Core models COS as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.cosd` (Rejected) SQL capability 'function.cosd' is unavailable for MsSqlServer.
- `function.cosh` (Rejected) SQL capability 'function.cosh' is unavailable for MsSqlServer.
- `function.cosine_distance` (Rejected) SQL capability 'function.cosine_distance' is unavailable for MsSqlServer.
- `function.cot` (Supported) Native-only COT accepts 1 argument(s). Types and semantics follow the server.
- `function.cotd` (Rejected) SQL capability 'function.cotd' is unavailable for MsSqlServer.
- `function.count` (Supported) Core models COUNT as a Aggregate function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.covar_pop` (Rejected) SQL capability 'function.covar_pop' is unavailable for MsSqlServer.
- `function.covar_samp` (Rejected) SQL capability 'function.covar_samp' is unavailable for MsSqlServer.
- `function.crc32` (Rejected) SQL capability 'function.crc32' is unavailable for MsSqlServer.
- `function.crypt_hash` (Rejected) SQL capability 'function.crypt_hash' is unavailable for MsSqlServer.
- `function.cume_dist` (Supported) Core models CUME_DIST as a Window function with 0 to 0 arguments. Argument, window and provider restrictions still apply.
- `function.curdate` (Rejected) SQL capability 'function.curdate' is unavailable for MsSqlServer.
- `function.current_database` (Rejected) SQL capability 'function.current_database' is unavailable for MsSqlServer.
- `function.current_role` (Rejected) SQL capability 'function.current_role' is unavailable for MsSqlServer.
- `function.current_schema` (Rejected) SQL capability 'function.current_schema' is unavailable for MsSqlServer.
- `function.current_schemas` (Rejected) SQL capability 'function.current_schemas' is unavailable for MsSqlServer.
- `function.curtime` (Rejected) SQL capability 'function.curtime' is unavailable for MsSqlServer.
- `function.datalength` (Supported) Native-only DATALENGTH accepts 1 argument(s). Types and semantics follow the server.
- `function.date_add` (Rejected) SQL capability 'function.date_add' is unavailable for MsSqlServer.
- `function.date_bin` (Rejected) SQL capability 'function.date_bin' is unavailable for MsSqlServer.
- `function.date_larger` (Rejected) SQL capability 'function.date_larger' is unavailable for MsSqlServer.
- `function.date_smaller` (Rejected) SQL capability 'function.date_smaller' is unavailable for MsSqlServer.
- `function.date_subtract` (Rejected) SQL capability 'function.date_subtract' is unavailable for MsSqlServer.
- `function.date_trunc` (Rejected) SQL capability 'function.date_trunc' is unavailable for MsSqlServer.
- `function.datemultirange` (Rejected) SQL capability 'function.datemultirange' is unavailable for MsSqlServer.
- `function.daterange` (Rejected) SQL capability 'function.daterange' is unavailable for MsSqlServer.
- `function.daterange_canonical` (Rejected) SQL capability 'function.daterange_canonical' is unavailable for MsSqlServer.
- `function.daterange_subdiff` (Rejected) SQL capability 'function.daterange_subdiff' is unavailable for MsSqlServer.
- `function.datetime` (Rejected) SQL capability 'function.datetime' is unavailable for MsSqlServer.
- `function.dayname` (Rejected) SQL capability 'function.dayname' is unavailable for MsSqlServer.
- `function.dayofmonth` (Rejected) SQL capability 'function.dayofmonth' is unavailable for MsSqlServer.
- `function.dayofweek` (Rejected) SQL capability 'function.dayofweek' is unavailable for MsSqlServer.
- `function.dayofyear` (Rejected) SQL capability 'function.dayofyear' is unavailable for MsSqlServer.
- `function.decode` (Rejected) SQL capability 'function.decode' is unavailable for MsSqlServer.
- `function.decompose` (Rejected) SQL capability 'function.decompose' is unavailable for MsSqlServer.
- `function.degrees` (Supported) Native-only DEGREES accepts 1 argument(s). Types and semantics follow the server.
- `function.dense_rank` (Supported) Core models DENSE_RANK as a Window function with 0 to 0 arguments. Argument, window and provider restrictions still apply.
- `function.dexp` (Rejected) SQL capability 'function.dexp' is unavailable for MsSqlServer.
- `function.diagonal` (Rejected) SQL capability 'function.diagonal' is unavailable for MsSqlServer.
- `function.diameter` (Rejected) SQL capability 'function.diameter' is unavailable for MsSqlServer.
- `function.difference` (Supported) Native-only DIFFERENCE accepts 2 argument(s). Types and semantics follow the server.
- `function.div` (Rejected) SQL capability 'function.div' is unavailable for MsSqlServer.
- `function.dlog1` (Rejected) SQL capability 'function.dlog1' is unavailable for MsSqlServer.
- `function.dlog10` (Rejected) SQL capability 'function.dlog10' is unavailable for MsSqlServer.
- `function.dround` (Rejected) SQL capability 'function.dround' is unavailable for MsSqlServer.
- `function.dtrunc` (Rejected) SQL capability 'function.dtrunc' is unavailable for MsSqlServer.
- `function.dump` (Rejected) SQL capability 'function.dump' is unavailable for MsSqlServer.
- `function.elt` (Rejected) SQL capability 'function.elt' is unavailable for MsSqlServer.
- `function.empty_blob` (Rejected) SQL capability 'function.empty_blob' is unavailable for MsSqlServer.
- `function.empty_clob` (Rejected) SQL capability 'function.empty_clob' is unavailable for MsSqlServer.
- `function.encode` (Rejected) SQL capability 'function.encode' is unavailable for MsSqlServer.
- `function.erf` (Rejected) SQL capability 'function.erf' is unavailable for MsSqlServer.
- `function.erfc` (Rejected) SQL capability 'function.erfc' is unavailable for MsSqlServer.
- `function.every` (Rejected) SQL capability 'function.every' is unavailable for MsSqlServer.
- `function.exp` (Supported) Core models EXP as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.export_set` (Rejected) SQL capability 'function.export_set' is unavailable for MsSqlServer.
- `function.extractvalue` (Rejected) SQL capability 'function.extractvalue' is unavailable for MsSqlServer.
- `function.factorial` (Rejected) SQL capability 'function.factorial' is unavailable for MsSqlServer.
- `function.family` (Rejected) SQL capability 'function.family' is unavailable for MsSqlServer.
- `function.field` (Rejected) SQL capability 'function.field' is unavailable for MsSqlServer.
- `function.find_in_set` (Rejected) SQL capability 'function.find_in_set' is unavailable for MsSqlServer.
- `function.first_day` (Rejected) SQL capability 'function.first_day' is unavailable for MsSqlServer.
- `function.first_value` (Supported) Core models FIRST_VALUE as a Window function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.float4` (Rejected) SQL capability 'function.float4' is unavailable for MsSqlServer.
- `function.float4larger` (Rejected) SQL capability 'function.float4larger' is unavailable for MsSqlServer.
- `function.float4smaller` (Rejected) SQL capability 'function.float4smaller' is unavailable for MsSqlServer.
- `function.float8` (Rejected) SQL capability 'function.float8' is unavailable for MsSqlServer.
- `function.float8larger` (Rejected) SQL capability 'function.float8larger' is unavailable for MsSqlServer.
- `function.float8smaller` (Rejected) SQL capability 'function.float8smaller' is unavailable for MsSqlServer.
- `function.floor` (Supported) Core models FLOOR as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.format_bytes` (Rejected) SQL capability 'function.format_bytes' is unavailable for MsSqlServer.
- `function.format_pico_time` (Rejected) SQL capability 'function.format_pico_time' is unavailable for MsSqlServer.
- `function.format_type` (Rejected) SQL capability 'function.format_type' is unavailable for MsSqlServer.
- `function.found_rows` (Rejected) SQL capability 'function.found_rows' is unavailable for MsSqlServer.
- `function.from_base64` (Rejected) SQL capability 'function.from_base64' is unavailable for MsSqlServer.
- `function.from_days` (Rejected) SQL capability 'function.from_days' is unavailable for MsSqlServer.
- `function.from_tz` (Rejected) SQL capability 'function.from_tz' is unavailable for MsSqlServer.
- `function.from_unixtime` (Rejected) SQL capability 'function.from_unixtime' is unavailable for MsSqlServer.
- `function.gcd` (Rejected) SQL capability 'function.gcd' is unavailable for MsSqlServer.
- `function.gen_random_uuid` (Rejected) SQL capability 'function.gen_random_uuid' is unavailable for MsSqlServer.
- `function.gen_uuid` (Rejected) SQL capability 'function.gen_uuid' is unavailable for MsSqlServer.
- `function.get_bit` (Rejected) SQL capability 'function.get_bit' requires SQL Server 2022+.
- `function.get_byte` (Rejected) SQL capability 'function.get_byte' is unavailable for MsSqlServer.
- `function.get_current_ts_config` (Rejected) SQL capability 'function.get_current_ts_config' is unavailable for MsSqlServer.
- `function.getdatabaseencoding` (Rejected) SQL capability 'function.getdatabaseencoding' is unavailable for MsSqlServer.
- `function.glob` (Rejected) SQL capability 'function.glob' is unavailable for MsSqlServer.
- `function.greatest` (Rejected) SQL capability 'function.greatest' is unavailable for MsSqlServer.
- `function.group_id` (Rejected) SQL capability 'function.group_id' is unavailable for MsSqlServer.
- `function.grouping` (Rejected) SQL capability 'function.grouping' is unavailable for MsSqlServer.
- `function.grouping_id` (Rejected) SQL capability 'function.grouping_id' is unavailable for MsSqlServer.
- `function.gtid_subset` (Rejected) SQL capability 'function.gtid_subset' is unavailable for MsSqlServer.
- `function.gtid_subtract` (Rejected) SQL capability 'function.gtid_subtract' is unavailable for MsSqlServer.
- `function.has_any_column_privilege` (Rejected) SQL capability 'function.has_any_column_privilege' is unavailable for MsSqlServer.
- `function.has_column_privilege` (Rejected) SQL capability 'function.has_column_privilege' is unavailable for MsSqlServer.
- `function.has_database_privilege` (Rejected) SQL capability 'function.has_database_privilege' is unavailable for MsSqlServer.
- `function.has_foreign_data_wrapper_privilege` (Rejected) SQL capability 'function.has_foreign_data_wrapper_privilege' is unavailable for MsSqlServer.
- `function.has_function_privilege` (Rejected) SQL capability 'function.has_function_privilege' is unavailable for MsSqlServer.
- `function.has_language_privilege` (Rejected) SQL capability 'function.has_language_privilege' is unavailable for MsSqlServer.
- `function.has_parameter_privilege` (Rejected) SQL capability 'function.has_parameter_privilege' is unavailable for MsSqlServer.
- `function.has_schema_privilege` (Rejected) SQL capability 'function.has_schema_privilege' is unavailable for MsSqlServer.
- `function.has_sequence_privilege` (Rejected) SQL capability 'function.has_sequence_privilege' is unavailable for MsSqlServer.
- `function.has_server_privilege` (Rejected) SQL capability 'function.has_server_privilege' is unavailable for MsSqlServer.
- `function.has_table_privilege` (Rejected) SQL capability 'function.has_table_privilege' is unavailable for MsSqlServer.
- `function.has_tablespace_privilege` (Rejected) SQL capability 'function.has_tablespace_privilege' is unavailable for MsSqlServer.
- `function.has_type_privilege` (Rejected) SQL capability 'function.has_type_privilege' is unavailable for MsSqlServer.
- `function.hash` (Rejected) SQL capability 'function.hash' is unavailable for MsSqlServer.
- `function.height` (Rejected) SQL capability 'function.height' is unavailable for MsSqlServer.
- `function.hex` (Rejected) SQL capability 'function.hex' is unavailable for MsSqlServer.
- `function.hex_decode` (Rejected) SQL capability 'function.hex_decode' is unavailable for MsSqlServer.
- `function.hex_encode` (Rejected) SQL capability 'function.hex_encode' is unavailable for MsSqlServer.
- `function.hextoraw` (Rejected) SQL capability 'function.hextoraw' is unavailable for MsSqlServer.
- `function.host` (Rejected) SQL capability 'function.host' is unavailable for MsSqlServer.
- `function.hostmask` (Rejected) SQL capability 'function.hostmask' is unavailable for MsSqlServer.
- `function.icu_version` (Rejected) SQL capability 'function.icu_version' is unavailable for MsSqlServer.
- `function.if` (Rejected) SQL capability 'function.if' is unavailable for MsSqlServer.
- `function.iif` (Rejected) SQL capability 'function.iif' is unavailable for MsSqlServer.
- `function.inet6_aton` (Rejected) SQL capability 'function.inet6_aton' is unavailable for MsSqlServer.
- `function.inet6_ntoa` (Rejected) SQL capability 'function.inet6_ntoa' is unavailable for MsSqlServer.
- `function.inet_aton` (Rejected) SQL capability 'function.inet_aton' is unavailable for MsSqlServer.
- `function.inet_merge` (Rejected) SQL capability 'function.inet_merge' is unavailable for MsSqlServer.
- `function.inet_ntoa` (Rejected) SQL capability 'function.inet_ntoa' is unavailable for MsSqlServer.
- `function.inet_same_family` (Rejected) SQL capability 'function.inet_same_family' is unavailable for MsSqlServer.
- `function.initcap` (Rejected) SQL capability 'function.initcap' is unavailable for MsSqlServer.
- `function.inner_product` (Rejected) SQL capability 'function.inner_product' is unavailable for MsSqlServer.
- `function.instr2` (Rejected) SQL capability 'function.instr2' is unavailable for MsSqlServer.
- `function.instr4` (Rejected) SQL capability 'function.instr4' is unavailable for MsSqlServer.
- `function.instrb` (Rejected) SQL capability 'function.instrb' is unavailable for MsSqlServer.
- `function.instrc` (Rejected) SQL capability 'function.instrc' is unavailable for MsSqlServer.
- `function.int2` (Rejected) SQL capability 'function.int2' is unavailable for MsSqlServer.
- `function.int2larger` (Rejected) SQL capability 'function.int2larger' is unavailable for MsSqlServer.
- `function.int2smaller` (Rejected) SQL capability 'function.int2smaller' is unavailable for MsSqlServer.
- `function.int4` (Rejected) SQL capability 'function.int4' is unavailable for MsSqlServer.
- `function.int4inc` (Rejected) SQL capability 'function.int4inc' is unavailable for MsSqlServer.
- `function.int4larger` (Rejected) SQL capability 'function.int4larger' is unavailable for MsSqlServer.
- `function.int4multirange` (Rejected) SQL capability 'function.int4multirange' is unavailable for MsSqlServer.
- `function.int4range` (Rejected) SQL capability 'function.int4range' is unavailable for MsSqlServer.
- `function.int4range_canonical` (Rejected) SQL capability 'function.int4range_canonical' is unavailable for MsSqlServer.
- `function.int4range_subdiff` (Rejected) SQL capability 'function.int4range_subdiff' is unavailable for MsSqlServer.
- `function.int4smaller` (Rejected) SQL capability 'function.int4smaller' is unavailable for MsSqlServer.
- `function.int8` (Rejected) SQL capability 'function.int8' is unavailable for MsSqlServer.
- `function.int8dec` (Rejected) SQL capability 'function.int8dec' is unavailable for MsSqlServer.
- `function.int8inc` (Rejected) SQL capability 'function.int8inc' is unavailable for MsSqlServer.
- `function.int8larger` (Rejected) SQL capability 'function.int8larger' is unavailable for MsSqlServer.
- `function.int8multirange` (Rejected) SQL capability 'function.int8multirange' is unavailable for MsSqlServer.
- `function.int8range` (Rejected) SQL capability 'function.int8range' is unavailable for MsSqlServer.
- `function.int8range_canonical` (Rejected) SQL capability 'function.int8range_canonical' is unavailable for MsSqlServer.
- `function.int8range_subdiff` (Rejected) SQL capability 'function.int8range_subdiff' is unavailable for MsSqlServer.
- `function.int8smaller` (Rejected) SQL capability 'function.int8smaller' is unavailable for MsSqlServer.
- `function.interval` (Rejected) SQL capability 'function.interval' is unavailable for MsSqlServer.
- `function.interval_larger` (Rejected) SQL capability 'function.interval_larger' is unavailable for MsSqlServer.
- `function.interval_smaller` (Rejected) SQL capability 'function.interval_smaller' is unavailable for MsSqlServer.
- `function.is_free_lock` (Rejected) SQL capability 'function.is_free_lock' is unavailable for MsSqlServer.
- `function.is_ipv4` (Rejected) SQL capability 'function.is_ipv4' is unavailable for MsSqlServer.
- `function.is_ipv4_compat` (Rejected) SQL capability 'function.is_ipv4_compat' is unavailable for MsSqlServer.
- `function.is_ipv4_mapped` (Rejected) SQL capability 'function.is_ipv4_mapped' is unavailable for MsSqlServer.
- `function.is_ipv6` (Rejected) SQL capability 'function.is_ipv6' is unavailable for MsSqlServer.
- `function.is_normalized` (Rejected) SQL capability 'function.is_normalized' is unavailable for MsSqlServer.
- `function.is_used_lock` (Rejected) SQL capability 'function.is_used_lock' is unavailable for MsSqlServer.
- `function.is_uuid` (Rejected) SQL capability 'function.is_uuid' is unavailable for MsSqlServer.
- `function.isclosed` (Rejected) SQL capability 'function.isclosed' is unavailable for MsSqlServer.
- `function.isdate` (Supported) Native-only ISDATE accepts 1 argument(s). Types and semantics follow the server.
- `function.isempty` (Rejected) SQL capability 'function.isempty' is unavailable for MsSqlServer.
- `function.isfinite` (Rejected) SQL capability 'function.isfinite' is unavailable for MsSqlServer.
- `function.ishorizontal` (Rejected) SQL capability 'function.ishorizontal' is unavailable for MsSqlServer.
- `function.isjson` (Supported) Native-only ISJSON accepts 1 argument(s). Types and semantics follow the server.
- `function.isnull` (Rejected) SQL capability 'function.isnull' is unavailable for MsSqlServer.
- `function.isnumeric` (Supported) Native-only ISNUMERIC accepts 1 argument(s). Types and semantics follow the server.
- `function.isopen` (Rejected) SQL capability 'function.isopen' is unavailable for MsSqlServer.
- `function.isparallel` (Rejected) SQL capability 'function.isparallel' is unavailable for MsSqlServer.
- `function.isperp` (Rejected) SQL capability 'function.isperp' is unavailable for MsSqlServer.
- `function.isvertical` (Rejected) SQL capability 'function.isvertical' is unavailable for MsSqlServer.
- `function.json` (Rejected) SQL capability 'function.json' is unavailable for MsSqlServer.
- `function.json_agg` (Rejected) SQL capability 'function.json_agg' is unavailable for MsSqlServer.
- `function.json_agg_strict` (Rejected) SQL capability 'function.json_agg_strict' is unavailable for MsSqlServer.
- `function.json_array` (Rejected) SQL capability 'function.json_array' is unavailable for MsSqlServer.
- `function.json_array_append` (Rejected) SQL capability 'function.json_array_append' is unavailable for MsSqlServer.
- `function.json_array_insert` (Rejected) SQL capability 'function.json_array_insert' is unavailable for MsSqlServer.
- `function.json_array_length` (Rejected) SQL capability 'function.json_array_length' is unavailable for MsSqlServer.
- `function.json_arrayagg` (Rejected) SQL capability 'function.json_arrayagg' is unavailable for MsSqlServer.
- `function.json_build_array` (Rejected) SQL capability 'function.json_build_array' is unavailable for MsSqlServer.
- `function.json_build_object` (Rejected) SQL capability 'function.json_build_object' is unavailable for MsSqlServer.
- `function.json_contains` (Rejected) SQL capability 'function.json_contains' is unavailable for MsSqlServer.
- `function.json_contains_path` (Rejected) SQL capability 'function.json_contains_path' is unavailable for MsSqlServer.
- `function.json_depth` (Rejected) SQL capability 'function.json_depth' is unavailable for MsSqlServer.
- `function.json_equal` (Rejected) SQL capability 'function.json_equal' is unavailable for MsSqlServer.
- `function.json_error_position` (Rejected) SQL capability 'function.json_error_position' is unavailable for MsSqlServer.
- `function.json_extract_path` (Rejected) SQL capability 'function.json_extract_path' is unavailable for MsSqlServer.
- `function.json_extract_path_text` (Rejected) SQL capability 'function.json_extract_path_text' is unavailable for MsSqlServer.
- `function.json_group_array` (Rejected) SQL capability 'function.json_group_array' is unavailable for MsSqlServer.
- `function.json_group_object` (Rejected) SQL capability 'function.json_group_object' is unavailable for MsSqlServer.
- `function.json_insert` (Rejected) SQL capability 'function.json_insert' is unavailable for MsSqlServer.
- `function.json_keys` (Rejected) SQL capability 'function.json_keys' is unavailable for MsSqlServer.
- `function.json_length` (Rejected) SQL capability 'function.json_length' is unavailable for MsSqlServer.
- `function.json_merge` (Rejected) SQL capability 'function.json_merge' is unavailable for MsSqlServer.
- `function.json_merge_patch` (Rejected) SQL capability 'function.json_merge_patch' is unavailable for MsSqlServer.
- `function.json_merge_preserve` (Rejected) SQL capability 'function.json_merge_preserve' is unavailable for MsSqlServer.
- `function.json_mergepatch` (Rejected) SQL capability 'function.json_mergepatch' is unavailable for MsSqlServer.
- `function.json_modify` (Supported) Native-only JSON_MODIFY accepts 3 argument(s). Types and semantics follow the server.
- `function.json_object` (Rejected) SQL capability 'function.json_object' is unavailable for MsSqlServer.
- `function.json_object_agg` (Rejected) SQL capability 'function.json_object_agg' is unavailable for MsSqlServer.
- `function.json_object_agg_strict` (Rejected) SQL capability 'function.json_object_agg_strict' is unavailable for MsSqlServer.
- `function.json_object_agg_unique` (Rejected) SQL capability 'function.json_object_agg_unique' is unavailable for MsSqlServer.
- `function.json_object_agg_unique_strict` (Rejected) SQL capability 'function.json_object_agg_unique_strict' is unavailable for MsSqlServer.
- `function.json_objectagg` (Rejected) SQL capability 'function.json_objectagg' is unavailable for MsSqlServer.
- `function.json_overlaps` (Rejected) SQL capability 'function.json_overlaps' is unavailable for MsSqlServer.
- `function.json_patch` (Rejected) SQL capability 'function.json_patch' is unavailable for MsSqlServer.
- `function.json_pretty` (Rejected) SQL capability 'function.json_pretty' is unavailable for MsSqlServer.
- `function.json_query` (Supported) Native-only JSON_QUERY accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.json_quote` (Rejected) SQL capability 'function.json_quote' is unavailable for MsSqlServer.
- `function.json_remove` (Rejected) SQL capability 'function.json_remove' is unavailable for MsSqlServer.
- `function.json_replace` (Rejected) SQL capability 'function.json_replace' is unavailable for MsSqlServer.
- `function.json_scalar` (Rejected) SQL capability 'function.json_scalar' is unavailable for MsSqlServer.
- `function.json_schema_valid` (Rejected) SQL capability 'function.json_schema_valid' is unavailable for MsSqlServer.
- `function.json_schema_validation_report` (Rejected) SQL capability 'function.json_schema_validation_report' is unavailable for MsSqlServer.
- `function.json_search` (Rejected) SQL capability 'function.json_search' is unavailable for MsSqlServer.
- `function.json_serialize` (Rejected) SQL capability 'function.json_serialize' is unavailable for MsSqlServer.
- `function.json_storage_free` (Rejected) SQL capability 'function.json_storage_free' is unavailable for MsSqlServer.
- `function.json_storage_size` (Rejected) SQL capability 'function.json_storage_size' is unavailable for MsSqlServer.
- `function.json_strip_nulls` (Rejected) SQL capability 'function.json_strip_nulls' is unavailable for MsSqlServer.
- `function.json_to_tsvector` (Rejected) SQL capability 'function.json_to_tsvector' is unavailable for MsSqlServer.
- `function.json_type` (Rejected) SQL capability 'function.json_type' is unavailable for MsSqlServer.
- `function.json_typeof` (Rejected) SQL capability 'function.json_typeof' is unavailable for MsSqlServer.
- `function.json_unquote` (Rejected) SQL capability 'function.json_unquote' is unavailable for MsSqlServer.
- `function.json_valid` (Rejected) SQL capability 'function.json_valid' is unavailable for MsSqlServer.
- `function.json_value` (Supported) Native-only JSON_VALUE accepts 2 argument(s). Types and semantics follow the server.
- `function.jsonb` (Rejected) SQL capability 'function.jsonb' is unavailable for MsSqlServer.
- `function.jsonb_agg` (Rejected) SQL capability 'function.jsonb_agg' is unavailable for MsSqlServer.
- `function.jsonb_agg_strict` (Rejected) SQL capability 'function.jsonb_agg_strict' is unavailable for MsSqlServer.
- `function.jsonb_array` (Rejected) SQL capability 'function.jsonb_array' is unavailable for MsSqlServer.
- `function.jsonb_array_length` (Rejected) SQL capability 'function.jsonb_array_length' is unavailable for MsSqlServer.
- `function.jsonb_build_array` (Rejected) SQL capability 'function.jsonb_build_array' is unavailable for MsSqlServer.
- `function.jsonb_build_object` (Rejected) SQL capability 'function.jsonb_build_object' is unavailable for MsSqlServer.
- `function.jsonb_extract` (Rejected) SQL capability 'function.jsonb_extract' is unavailable for MsSqlServer.
- `function.jsonb_extract_path` (Rejected) SQL capability 'function.jsonb_extract_path' is unavailable for MsSqlServer.
- `function.jsonb_extract_path_text` (Rejected) SQL capability 'function.jsonb_extract_path_text' is unavailable for MsSqlServer.
- `function.jsonb_group_array` (Rejected) SQL capability 'function.jsonb_group_array' is unavailable for MsSqlServer.
- `function.jsonb_group_object` (Rejected) SQL capability 'function.jsonb_group_object' is unavailable for MsSqlServer.
- `function.jsonb_insert` (Rejected) SQL capability 'function.jsonb_insert' is unavailable for MsSqlServer.
- `function.jsonb_object` (Rejected) SQL capability 'function.jsonb_object' is unavailable for MsSqlServer.
- `function.jsonb_object_agg` (Rejected) SQL capability 'function.jsonb_object_agg' is unavailable for MsSqlServer.
- `function.jsonb_object_agg_strict` (Rejected) SQL capability 'function.jsonb_object_agg_strict' is unavailable for MsSqlServer.
- `function.jsonb_object_agg_unique` (Rejected) SQL capability 'function.jsonb_object_agg_unique' is unavailable for MsSqlServer.
- `function.jsonb_object_agg_unique_strict` (Rejected) SQL capability 'function.jsonb_object_agg_unique_strict' is unavailable for MsSqlServer.
- `function.jsonb_patch` (Rejected) SQL capability 'function.jsonb_patch' is unavailable for MsSqlServer.
- `function.jsonb_path_exists` (Rejected) SQL capability 'function.jsonb_path_exists' is unavailable for MsSqlServer.
- `function.jsonb_path_exists_opr` (Rejected) SQL capability 'function.jsonb_path_exists_opr' is unavailable for MsSqlServer.
- `function.jsonb_path_exists_tz` (Rejected) SQL capability 'function.jsonb_path_exists_tz' is unavailable for MsSqlServer.
- `function.jsonb_path_match` (Rejected) SQL capability 'function.jsonb_path_match' is unavailable for MsSqlServer.
- `function.jsonb_path_match_opr` (Rejected) SQL capability 'function.jsonb_path_match_opr' is unavailable for MsSqlServer.
- `function.jsonb_path_match_tz` (Rejected) SQL capability 'function.jsonb_path_match_tz' is unavailable for MsSqlServer.
- `function.jsonb_path_query_array` (Rejected) SQL capability 'function.jsonb_path_query_array' is unavailable for MsSqlServer.
- `function.jsonb_path_query_array_tz` (Rejected) SQL capability 'function.jsonb_path_query_array_tz' is unavailable for MsSqlServer.
- `function.jsonb_path_query_first` (Rejected) SQL capability 'function.jsonb_path_query_first' is unavailable for MsSqlServer.
- `function.jsonb_path_query_first_tz` (Rejected) SQL capability 'function.jsonb_path_query_first_tz' is unavailable for MsSqlServer.
- `function.jsonb_pretty` (Rejected) SQL capability 'function.jsonb_pretty' is unavailable for MsSqlServer.
- `function.jsonb_remove` (Rejected) SQL capability 'function.jsonb_remove' is unavailable for MsSqlServer.
- `function.jsonb_replace` (Rejected) SQL capability 'function.jsonb_replace' is unavailable for MsSqlServer.
- `function.jsonb_set` (Rejected) SQL capability 'function.jsonb_set' is unavailable for MsSqlServer.
- `function.jsonb_set_lax` (Rejected) SQL capability 'function.jsonb_set_lax' is unavailable for MsSqlServer.
- `function.jsonb_strip_nulls` (Rejected) SQL capability 'function.jsonb_strip_nulls' is unavailable for MsSqlServer.
- `function.jsonb_to_tsvector` (Rejected) SQL capability 'function.jsonb_to_tsvector' is unavailable for MsSqlServer.
- `function.jsonb_typeof` (Rejected) SQL capability 'function.jsonb_typeof' is unavailable for MsSqlServer.
- `function.julianday` (Rejected) SQL capability 'function.julianday' is unavailable for MsSqlServer.
- `function.justify_days` (Rejected) SQL capability 'function.justify_days' is unavailable for MsSqlServer.
- `function.justify_hours` (Rejected) SQL capability 'function.justify_hours' is unavailable for MsSqlServer.
- `function.justify_interval` (Rejected) SQL capability 'function.justify_interval' is unavailable for MsSqlServer.
- `function.kurtosis_pop` (Rejected) SQL capability 'function.kurtosis_pop' is unavailable for MsSqlServer.
- `function.kurtosis_samp` (Rejected) SQL capability 'function.kurtosis_samp' is unavailable for MsSqlServer.
- `function.l1_distance` (Rejected) SQL capability 'function.l1_distance' is unavailable for MsSqlServer.
- `function.l2_distance` (Rejected) SQL capability 'function.l2_distance' is unavailable for MsSqlServer.
- `function.lag` (Supported) Core models LAG as a Window function with 1 to 3 arguments. Argument, window and provider restrictions still apply.
- `function.lag.negative_offset` (Rejected) SQL capability 'function.lag.negative_offset' is not supported by provider MsSqlServer for this Core plan.
- `function.last_day` (Rejected) SQL capability 'function.last_day' is unavailable for MsSqlServer.
- `function.last_insert_id` (Rejected) SQL capability 'function.last_insert_id' is unavailable for MsSqlServer.
- `function.last_insert_rowid` (Rejected) SQL capability 'function.last_insert_rowid' is unavailable for MsSqlServer.
- `function.last_value` (Supported) Core models LAST_VALUE as a Window function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.lcase` (Rejected) SQL capability 'function.lcase' is unavailable for MsSqlServer.
- `function.lcm` (Rejected) SQL capability 'function.lcm' is unavailable for MsSqlServer.
- `function.lead` (Supported) Core models LEAD as a Window function with 1 to 3 arguments. Argument, window and provider restrictions still apply.
- `function.lead.negative_offset` (Rejected) SQL capability 'function.lead.negative_offset' is not supported by provider MsSqlServer for this Core plan.
- `function.least` (Rejected) SQL capability 'function.least' is unavailable for MsSqlServer.
- `function.left` (Supported) Native-only LEFT accepts 2 argument(s). Types and semantics follow the server.
- `function.left_shift` (Rejected) SQL capability 'function.left_shift' requires SQL Server 2022+.
- `function.length2` (Rejected) SQL capability 'function.length2' is unavailable for MsSqlServer.
- `function.length4` (Rejected) SQL capability 'function.length4' is unavailable for MsSqlServer.
- `function.lengthb` (Rejected) SQL capability 'function.lengthb' is unavailable for MsSqlServer.
- `function.lengthc` (Rejected) SQL capability 'function.lengthc' is unavailable for MsSqlServer.
- `function.like` (Rejected) SQL capability 'function.like' is unavailable for MsSqlServer.
- `function.like_escape` (Rejected) SQL capability 'function.like_escape' is unavailable for MsSqlServer.
- `function.likely` (Rejected) SQL capability 'function.likely' is unavailable for MsSqlServer.
- `function.line` (Rejected) SQL capability 'function.line' is unavailable for MsSqlServer.
- `function.ln` (Rejected) SQL capability 'function.ln' is unavailable for MsSqlServer.
- `function.lnnvl` (Rejected) SQL capability 'function.lnnvl' is unavailable for MsSqlServer.
- `function.log` (Supported) Native-only LOG accepts 1 to 2 argument(s). Base and argument order follow the server.
- `function.log10` (Supported) Native-only LOG10 accepts 1 argument(s). Types and semantics follow the server.
- `function.log2` (Rejected) SQL capability 'function.log2' is unavailable for MsSqlServer.
- `function.lower` (Supported) Core models LOWER as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.lower_inc` (Rejected) SQL capability 'function.lower_inc' is unavailable for MsSqlServer.
- `function.lower_inf` (Rejected) SQL capability 'function.lower_inf' is unavailable for MsSqlServer.
- `function.lpad` (Rejected) SQL capability 'function.lpad' is unavailable for MsSqlServer.
- `function.lseg` (Rejected) SQL capability 'function.lseg' is unavailable for MsSqlServer.
- `function.ltrim` (Supported) Core models LTRIM as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.macaddr` (Rejected) SQL capability 'function.macaddr' is unavailable for MsSqlServer.
- `function.macaddr8` (Rejected) SQL capability 'function.macaddr8' is unavailable for MsSqlServer.
- `function.macaddr8_set7bit` (Rejected) SQL capability 'function.macaddr8_set7bit' is unavailable for MsSqlServer.
- `function.make_date` (Rejected) SQL capability 'function.make_date' is unavailable for MsSqlServer.
- `function.make_dbkey` (Rejected) SQL capability 'function.make_dbkey' is unavailable for MsSqlServer.
- `function.make_interval` (Rejected) SQL capability 'function.make_interval' is unavailable for MsSqlServer.
- `function.make_set` (Rejected) SQL capability 'function.make_set' is unavailable for MsSqlServer.
- `function.make_time` (Rejected) SQL capability 'function.make_time' is unavailable for MsSqlServer.
- `function.make_timestamp` (Rejected) SQL capability 'function.make_timestamp' is unavailable for MsSqlServer.
- `function.make_timestamptz` (Rejected) SQL capability 'function.make_timestamptz' is unavailable for MsSqlServer.
- `function.makedate` (Rejected) SQL capability 'function.makedate' is unavailable for MsSqlServer.
- `function.maketime` (Rejected) SQL capability 'function.maketime' is unavailable for MsSqlServer.
- `function.masklen` (Rejected) SQL capability 'function.masklen' is unavailable for MsSqlServer.
- `function.max` (Supported) Core models MAX as a Aggregate function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.maxvalue` (Rejected) SQL capability 'function.maxvalue' is unavailable for MsSqlServer.
- `function.mbrcontains` (Rejected) SQL capability 'function.mbrcontains' is unavailable for MsSqlServer.
- `function.mbrcoveredby` (Rejected) SQL capability 'function.mbrcoveredby' is unavailable for MsSqlServer.
- `function.mbrcovers` (Rejected) SQL capability 'function.mbrcovers' is unavailable for MsSqlServer.
- `function.mbrdisjoint` (Rejected) SQL capability 'function.mbrdisjoint' is unavailable for MsSqlServer.
- `function.mbrequals` (Rejected) SQL capability 'function.mbrequals' is unavailable for MsSqlServer.
- `function.mbrintersects` (Rejected) SQL capability 'function.mbrintersects' is unavailable for MsSqlServer.
- `function.mbroverlaps` (Rejected) SQL capability 'function.mbroverlaps' is unavailable for MsSqlServer.
- `function.mbrtouches` (Rejected) SQL capability 'function.mbrtouches' is unavailable for MsSqlServer.
- `function.mbrwithin` (Rejected) SQL capability 'function.mbrwithin' is unavailable for MsSqlServer.
- `function.md5` (Rejected) SQL capability 'function.md5' is unavailable for MsSqlServer.
- `function.median` (Rejected) SQL capability 'function.median' is unavailable for MsSqlServer.
- `function.mid` (Rejected) SQL capability 'function.mid' is unavailable for MsSqlServer.
- `function.min` (Supported) Core models MIN as a Aggregate function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.min_scale` (Rejected) SQL capability 'function.min_scale' is unavailable for MsSqlServer.
- `function.minvalue` (Rejected) SQL capability 'function.minvalue' is unavailable for MsSqlServer.
- `function.mod` (Rejected) SQL capability 'function.mod' is unavailable for MsSqlServer.
- `function.money` (Rejected) SQL capability 'function.money' is unavailable for MsSqlServer.
- `function.monthname` (Rejected) SQL capability 'function.monthname' is unavailable for MsSqlServer.
- `function.months_between` (Rejected) SQL capability 'function.months_between' is unavailable for MsSqlServer.
- `function.multirange` (Rejected) SQL capability 'function.multirange' is unavailable for MsSqlServer.
- `function.name` (Rejected) SQL capability 'function.name' is unavailable for MsSqlServer.
- `function.name_const` (Rejected) SQL capability 'function.name_const' is unavailable for MsSqlServer.
- `function.nanvl` (Rejected) SQL capability 'function.nanvl' is unavailable for MsSqlServer.
- `function.nchar` (Supported) Native-only NCHAR accepts 1 argument(s). Types and semantics follow the server.
- `function.nchr` (Rejected) SQL capability 'function.nchr' is unavailable for MsSqlServer.
- `function.netmask` (Rejected) SQL capability 'function.netmask' is unavailable for MsSqlServer.
- `function.network` (Rejected) SQL capability 'function.network' is unavailable for MsSqlServer.
- `function.network_larger` (Rejected) SQL capability 'function.network_larger' is unavailable for MsSqlServer.
- `function.network_smaller` (Rejected) SQL capability 'function.network_smaller' is unavailable for MsSqlServer.
- `function.new_time` (Rejected) SQL capability 'function.new_time' is unavailable for MsSqlServer.
- `function.next_day` (Rejected) SQL capability 'function.next_day' is unavailable for MsSqlServer.
- `function.nls_charset_decl_len` (Rejected) SQL capability 'function.nls_charset_decl_len' is unavailable for MsSqlServer.
- `function.nls_charset_id` (Rejected) SQL capability 'function.nls_charset_id' is unavailable for MsSqlServer.
- `function.nls_charset_name` (Rejected) SQL capability 'function.nls_charset_name' is unavailable for MsSqlServer.
- `function.nls_collation_id` (Rejected) SQL capability 'function.nls_collation_id' is unavailable for MsSqlServer.
- `function.nls_collation_name` (Rejected) SQL capability 'function.nls_collation_name' is unavailable for MsSqlServer.
- `function.nls_initcap` (Rejected) SQL capability 'function.nls_initcap' is unavailable for MsSqlServer.
- `function.nls_lower` (Rejected) SQL capability 'function.nls_lower' is unavailable for MsSqlServer.
- `function.nls_upper` (Rejected) SQL capability 'function.nls_upper' is unavailable for MsSqlServer.
- `function.nlssort` (Rejected) SQL capability 'function.nlssort' is unavailable for MsSqlServer.
- `function.normalize` (Rejected) SQL capability 'function.normalize' is unavailable for MsSqlServer.
- `function.normalize_decfloat` (Rejected) SQL capability 'function.normalize_decfloat' is unavailable for MsSqlServer.
- `function.notlike` (Rejected) SQL capability 'function.notlike' is unavailable for MsSqlServer.
- `function.npoints` (Rejected) SQL capability 'function.npoints' is unavailable for MsSqlServer.
- `function.nth_value` (Rejected) SQL capability 'function.nth_value' is not supported by provider MsSqlServer for this Core plan.
- `function.ntile` (Supported) Core models NTILE as a Window function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.nullif` (Supported) Core models NULLIF as a Scalar function with 2 to 2 arguments. Argument, window and provider restrictions still apply.
- `function.num_nonnulls` (Rejected) SQL capability 'function.num_nonnulls' is unavailable for MsSqlServer.
- `function.num_nulls` (Rejected) SQL capability 'function.num_nulls' is unavailable for MsSqlServer.
- `function.numeric` (Rejected) SQL capability 'function.numeric' is unavailable for MsSqlServer.
- `function.numeric_div_trunc` (Rejected) SQL capability 'function.numeric_div_trunc' is unavailable for MsSqlServer.
- `function.numeric_exp` (Rejected) SQL capability 'function.numeric_exp' is unavailable for MsSqlServer.
- `function.numeric_inc` (Rejected) SQL capability 'function.numeric_inc' is unavailable for MsSqlServer.
- `function.numeric_larger` (Rejected) SQL capability 'function.numeric_larger' is unavailable for MsSqlServer.
- `function.numeric_ln` (Rejected) SQL capability 'function.numeric_ln' is unavailable for MsSqlServer.
- `function.numeric_log` (Rejected) SQL capability 'function.numeric_log' is unavailable for MsSqlServer.
- `function.numeric_smaller` (Rejected) SQL capability 'function.numeric_smaller' is unavailable for MsSqlServer.
- `function.numeric_sqrt` (Rejected) SQL capability 'function.numeric_sqrt' is unavailable for MsSqlServer.
- `function.nummultirange` (Rejected) SQL capability 'function.nummultirange' is unavailable for MsSqlServer.
- `function.numnode` (Rejected) SQL capability 'function.numnode' is unavailable for MsSqlServer.
- `function.numrange` (Rejected) SQL capability 'function.numrange' is unavailable for MsSqlServer.
- `function.numrange_subdiff` (Rejected) SQL capability 'function.numrange_subdiff' is unavailable for MsSqlServer.
- `function.numtodsinterval` (Rejected) SQL capability 'function.numtodsinterval' is unavailable for MsSqlServer.
- `function.numtoyminterval` (Rejected) SQL capability 'function.numtoyminterval' is unavailable for MsSqlServer.
- `function.nvl2` (Rejected) SQL capability 'function.nvl2' is unavailable for MsSqlServer.
- `function.obj_description` (Rejected) SQL capability 'function.obj_description' is unavailable for MsSqlServer.
- `function.oct` (Rejected) SQL capability 'function.oct' is unavailable for MsSqlServer.
- `function.octet_length` (Rejected) SQL capability 'function.octet_length' is unavailable for MsSqlServer.
- `function.oid` (Rejected) SQL capability 'function.oid' is unavailable for MsSqlServer.
- `function.oidlarger` (Rejected) SQL capability 'function.oidlarger' is unavailable for MsSqlServer.
- `function.oidsmaller` (Rejected) SQL capability 'function.oidsmaller' is unavailable for MsSqlServer.
- `function.ora_hash` (Rejected) SQL capability 'function.ora_hash' is unavailable for MsSqlServer.
- `function.oracle_sysdate` (Rejected) Oracle SYSDATE is native-only because its server-clock DATE semantics are not interchangeable with provider current-timestamp functions.
- `function.ord` (Rejected) SQL capability 'function.ord' is unavailable for MsSqlServer.
- `function.overlaps` (Rejected) SQL capability 'function.overlaps' is unavailable for MsSqlServer.
- `function.overlay` (Rejected) SQL capability 'function.overlay' is unavailable for MsSqlServer.
- `function.parse_ident` (Rejected) SQL capability 'function.parse_ident' is unavailable for MsSqlServer.
- `function.path` (Rejected) SQL capability 'function.path' is unavailable for MsSqlServer.
- `function.patindex` (Supported) Native-only PATINDEX accepts 2 argument(s). Types and semantics follow the server.
- `function.pclose` (Rejected) SQL capability 'function.pclose' is unavailable for MsSqlServer.
- `function.percent_rank` (Supported) Core models PERCENT_RANK as a Window function with 0 to 0 arguments. Argument, window and provider restrictions still apply.
- `function.period_add` (Rejected) SQL capability 'function.period_add' is unavailable for MsSqlServer.
- `function.period_diff` (Rejected) SQL capability 'function.period_diff' is unavailable for MsSqlServer.
- `function.pg_backend_pid` (Rejected) SQL capability 'function.pg_backend_pid' is unavailable for MsSqlServer.
- `function.pg_basetype` (Rejected) SQL capability 'function.pg_basetype' is unavailable for MsSqlServer.
- `function.pg_blocking_pids` (Rejected) SQL capability 'function.pg_blocking_pids' is unavailable for MsSqlServer.
- `function.pg_char_to_encoding` (Rejected) SQL capability 'function.pg_char_to_encoding' is unavailable for MsSqlServer.
- `function.pg_client_encoding` (Rejected) SQL capability 'function.pg_client_encoding' is unavailable for MsSqlServer.
- `function.pg_collation_actual_version` (Rejected) SQL capability 'function.pg_collation_actual_version' is unavailable for MsSqlServer.
- `function.pg_collation_for` (Rejected) SQL capability 'function.pg_collation_for' is unavailable for MsSqlServer.
- `function.pg_collation_is_visible` (Rejected) SQL capability 'function.pg_collation_is_visible' is unavailable for MsSqlServer.
- `function.pg_column_compression` (Rejected) SQL capability 'function.pg_column_compression' is unavailable for MsSqlServer.
- `function.pg_column_is_updatable` (Rejected) SQL capability 'function.pg_column_is_updatable' is unavailable for MsSqlServer.
- `function.pg_column_size` (Rejected) SQL capability 'function.pg_column_size' is unavailable for MsSqlServer.
- `function.pg_column_toast_chunk_id` (Rejected) SQL capability 'function.pg_column_toast_chunk_id' is unavailable for MsSqlServer.
- `function.pg_conf_load_time` (Rejected) SQL capability 'function.pg_conf_load_time' is unavailable for MsSqlServer.
- `function.pg_conversion_is_visible` (Rejected) SQL capability 'function.pg_conversion_is_visible' is unavailable for MsSqlServer.
- `function.pg_current_snapshot` (Rejected) SQL capability 'function.pg_current_snapshot' is unavailable for MsSqlServer.
- `function.pg_current_wal_flush_lsn` (Rejected) SQL capability 'function.pg_current_wal_flush_lsn' is unavailable for MsSqlServer.
- `function.pg_current_wal_insert_lsn` (Rejected) SQL capability 'function.pg_current_wal_insert_lsn' is unavailable for MsSqlServer.
- `function.pg_current_wal_lsn` (Rejected) SQL capability 'function.pg_current_wal_lsn' is unavailable for MsSqlServer.
- `function.pg_database_collation_actual_version` (Rejected) SQL capability 'function.pg_database_collation_actual_version' is unavailable for MsSqlServer.
- `function.pg_database_size` (Rejected) SQL capability 'function.pg_database_size' is unavailable for MsSqlServer.
- `function.pg_describe_object` (Rejected) SQL capability 'function.pg_describe_object' is unavailable for MsSqlServer.
- `function.pg_encoding_max_length` (Rejected) SQL capability 'function.pg_encoding_max_length' is unavailable for MsSqlServer.
- `function.pg_encoding_to_char` (Rejected) SQL capability 'function.pg_encoding_to_char' is unavailable for MsSqlServer.
- `function.pg_function_is_visible` (Rejected) SQL capability 'function.pg_function_is_visible' is unavailable for MsSqlServer.
- `function.pg_get_function_arg_default` (Rejected) SQL capability 'function.pg_get_function_arg_default' is unavailable for MsSqlServer.
- `function.pg_get_function_arguments` (Rejected) SQL capability 'function.pg_get_function_arguments' is unavailable for MsSqlServer.
- `function.pg_get_function_identity_arguments` (Rejected) SQL capability 'function.pg_get_function_identity_arguments' is unavailable for MsSqlServer.
- `function.pg_get_function_result` (Rejected) SQL capability 'function.pg_get_function_result' is unavailable for MsSqlServer.
- `function.pg_get_function_sqlbody` (Rejected) SQL capability 'function.pg_get_function_sqlbody' is unavailable for MsSqlServer.
- `function.pg_get_functiondef` (Rejected) SQL capability 'function.pg_get_functiondef' is unavailable for MsSqlServer.
- `function.pg_get_partition_constraintdef` (Rejected) SQL capability 'function.pg_get_partition_constraintdef' is unavailable for MsSqlServer.
- `function.pg_get_partkeydef` (Rejected) SQL capability 'function.pg_get_partkeydef' is unavailable for MsSqlServer.
- `function.pg_get_replica_identity_index` (Rejected) SQL capability 'function.pg_get_replica_identity_index' is unavailable for MsSqlServer.
- `function.pg_get_serial_sequence` (Rejected) SQL capability 'function.pg_get_serial_sequence' is unavailable for MsSqlServer.
- `function.pg_get_statisticsobjdef` (Rejected) SQL capability 'function.pg_get_statisticsobjdef' is unavailable for MsSqlServer.
- `function.pg_get_statisticsobjdef_columns` (Rejected) SQL capability 'function.pg_get_statisticsobjdef_columns' is unavailable for MsSqlServer.
- `function.pg_get_statisticsobjdef_expressions` (Rejected) SQL capability 'function.pg_get_statisticsobjdef_expressions' is unavailable for MsSqlServer.
- `function.pg_get_userbyid` (Rejected) SQL capability 'function.pg_get_userbyid' is unavailable for MsSqlServer.
- `function.pg_has_role` (Rejected) SQL capability 'function.pg_has_role' is unavailable for MsSqlServer.
- `function.pg_index_column_has_property` (Rejected) SQL capability 'function.pg_index_column_has_property' is unavailable for MsSqlServer.
- `function.pg_index_has_property` (Rejected) SQL capability 'function.pg_index_has_property' is unavailable for MsSqlServer.
- `function.pg_indexam_has_property` (Rejected) SQL capability 'function.pg_indexam_has_property' is unavailable for MsSqlServer.
- `function.pg_indexes_size` (Rejected) SQL capability 'function.pg_indexes_size' is unavailable for MsSqlServer.
- `function.pg_input_error_info` (Rejected) SQL capability 'function.pg_input_error_info' is unavailable for MsSqlServer.
- `function.pg_input_is_valid` (Rejected) SQL capability 'function.pg_input_is_valid' is unavailable for MsSqlServer.
- `function.pg_is_in_recovery` (Rejected) SQL capability 'function.pg_is_in_recovery' is unavailable for MsSqlServer.
- `function.pg_is_other_temp_schema` (Rejected) SQL capability 'function.pg_is_other_temp_schema' is unavailable for MsSqlServer.
- `function.pg_jit_available` (Rejected) SQL capability 'function.pg_jit_available' is unavailable for MsSqlServer.
- `function.pg_last_wal_receive_lsn` (Rejected) SQL capability 'function.pg_last_wal_receive_lsn' is unavailable for MsSqlServer.
- `function.pg_last_wal_replay_lsn` (Rejected) SQL capability 'function.pg_last_wal_replay_lsn' is unavailable for MsSqlServer.
- `function.pg_last_xact_replay_timestamp` (Rejected) SQL capability 'function.pg_last_xact_replay_timestamp' is unavailable for MsSqlServer.
- `function.pg_lsn` (Rejected) SQL capability 'function.pg_lsn' is unavailable for MsSqlServer.
- `function.pg_lsn_larger` (Rejected) SQL capability 'function.pg_lsn_larger' is unavailable for MsSqlServer.
- `function.pg_lsn_smaller` (Rejected) SQL capability 'function.pg_lsn_smaller' is unavailable for MsSqlServer.
- `function.pg_my_temp_schema` (Rejected) SQL capability 'function.pg_my_temp_schema' is unavailable for MsSqlServer.
- `function.pg_notification_queue_usage` (Rejected) SQL capability 'function.pg_notification_queue_usage' is unavailable for MsSqlServer.
- `function.pg_opclass_is_visible` (Rejected) SQL capability 'function.pg_opclass_is_visible' is unavailable for MsSqlServer.
- `function.pg_operator_is_visible` (Rejected) SQL capability 'function.pg_operator_is_visible' is unavailable for MsSqlServer.
- `function.pg_opfamily_is_visible` (Rejected) SQL capability 'function.pg_opfamily_is_visible' is unavailable for MsSqlServer.
- `function.pg_partition_root` (Rejected) SQL capability 'function.pg_partition_root' is unavailable for MsSqlServer.
- `function.pg_postmaster_start_time` (Rejected) SQL capability 'function.pg_postmaster_start_time' is unavailable for MsSqlServer.
- `function.pg_relation_filenode` (Rejected) SQL capability 'function.pg_relation_filenode' is unavailable for MsSqlServer.
- `function.pg_relation_filepath` (Rejected) SQL capability 'function.pg_relation_filepath' is unavailable for MsSqlServer.
- `function.pg_relation_is_publishable` (Rejected) SQL capability 'function.pg_relation_is_publishable' is unavailable for MsSqlServer.
- `function.pg_relation_is_updatable` (Rejected) SQL capability 'function.pg_relation_is_updatable' is unavailable for MsSqlServer.
- `function.pg_relation_size` (Rejected) SQL capability 'function.pg_relation_size' is unavailable for MsSqlServer.
- `function.pg_safe_snapshot_blocking_pids` (Rejected) SQL capability 'function.pg_safe_snapshot_blocking_pids' is unavailable for MsSqlServer.
- `function.pg_settings_get_flags` (Rejected) SQL capability 'function.pg_settings_get_flags' is unavailable for MsSqlServer.
- `function.pg_size_bytes` (Rejected) SQL capability 'function.pg_size_bytes' is unavailable for MsSqlServer.
- `function.pg_size_pretty` (Rejected) SQL capability 'function.pg_size_pretty' is unavailable for MsSqlServer.
- `function.pg_snapshot_xmax` (Rejected) SQL capability 'function.pg_snapshot_xmax' is unavailable for MsSqlServer.
- `function.pg_snapshot_xmin` (Rejected) SQL capability 'function.pg_snapshot_xmin' is unavailable for MsSqlServer.
- `function.pg_stat_get_analyze_count` (Rejected) SQL capability 'function.pg_stat_get_analyze_count' is unavailable for MsSqlServer.
- `function.pg_stat_get_autoanalyze_count` (Rejected) SQL capability 'function.pg_stat_get_autoanalyze_count' is unavailable for MsSqlServer.
- `function.pg_stat_get_autovacuum_count` (Rejected) SQL capability 'function.pg_stat_get_autovacuum_count' is unavailable for MsSqlServer.
- `function.pg_stat_get_backend_activity_start` (Rejected) SQL capability 'function.pg_stat_get_backend_activity_start' is unavailable for MsSqlServer.
- `function.pg_stat_get_backend_client_port` (Rejected) SQL capability 'function.pg_stat_get_backend_client_port' is unavailable for MsSqlServer.
- `function.pg_stat_get_backend_dbid` (Rejected) SQL capability 'function.pg_stat_get_backend_dbid' is unavailable for MsSqlServer.
- `function.pg_stat_get_backend_pid` (Rejected) SQL capability 'function.pg_stat_get_backend_pid' is unavailable for MsSqlServer.
- `function.pg_stat_get_backend_start` (Rejected) SQL capability 'function.pg_stat_get_backend_start' is unavailable for MsSqlServer.
- `function.pg_stat_get_backend_userid` (Rejected) SQL capability 'function.pg_stat_get_backend_userid' is unavailable for MsSqlServer.
- `function.pg_stat_get_backend_wait_event` (Rejected) SQL capability 'function.pg_stat_get_backend_wait_event' is unavailable for MsSqlServer.
- `function.pg_stat_get_backend_wait_event_type` (Rejected) SQL capability 'function.pg_stat_get_backend_wait_event_type' is unavailable for MsSqlServer.
- `function.pg_stat_get_backend_xact_start` (Rejected) SQL capability 'function.pg_stat_get_backend_xact_start' is unavailable for MsSqlServer.
- `function.pg_stat_get_bgwriter_buf_written_clean` (Rejected) SQL capability 'function.pg_stat_get_bgwriter_buf_written_clean' is unavailable for MsSqlServer.
- `function.pg_stat_get_bgwriter_maxwritten_clean` (Rejected) SQL capability 'function.pg_stat_get_bgwriter_maxwritten_clean' is unavailable for MsSqlServer.
- `function.pg_stat_get_blocks_fetched` (Rejected) SQL capability 'function.pg_stat_get_blocks_fetched' is unavailable for MsSqlServer.
- `function.pg_stat_get_blocks_hit` (Rejected) SQL capability 'function.pg_stat_get_blocks_hit' is unavailable for MsSqlServer.
- `function.pg_stat_get_buf_alloc` (Rejected) SQL capability 'function.pg_stat_get_buf_alloc' is unavailable for MsSqlServer.
- `function.pg_stat_get_checkpointer_buffers_written` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_buffers_written' is unavailable for MsSqlServer.
- `function.pg_stat_get_checkpointer_num_requested` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_num_requested' is unavailable for MsSqlServer.
- `function.pg_stat_get_checkpointer_num_timed` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_num_timed' is unavailable for MsSqlServer.
- `function.pg_stat_get_checkpointer_restartpoints_performed` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_restartpoints_performed' is unavailable for MsSqlServer.
- `function.pg_stat_get_checkpointer_restartpoints_requested` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_restartpoints_requested' is unavailable for MsSqlServer.
- `function.pg_stat_get_checkpointer_restartpoints_timed` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_restartpoints_timed' is unavailable for MsSqlServer.
- `function.pg_stat_get_checkpointer_sync_time` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_sync_time' is unavailable for MsSqlServer.
- `function.pg_stat_get_checkpointer_write_time` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_write_time' is unavailable for MsSqlServer.
- `function.pg_stat_get_db_active_time` (Rejected) SQL capability 'function.pg_stat_get_db_active_time' is unavailable for MsSqlServer.
- `function.pg_stat_get_db_blk_read_time` (Rejected) SQL capability 'function.pg_stat_get_db_blk_read_time' is unavailable for MsSqlServer.
- `function.pg_stat_get_db_blk_write_time` (Rejected) SQL capability 'function.pg_stat_get_db_blk_write_time' is unavailable for MsSqlServer.
- `function.pg_stat_get_db_blocks_fetched` (Rejected) SQL capability 'function.pg_stat_get_db_blocks_fetched' is unavailable for MsSqlServer.
- `function.pg_stat_get_db_blocks_hit` (Rejected) SQL capability 'function.pg_stat_get_db_blocks_hit' is unavailable for MsSqlServer.
- `function.pg_stat_get_db_checksum_failures` (Rejected) SQL capability 'function.pg_stat_get_db_checksum_failures' is unavailable for MsSqlServer.
- `function.pg_stat_get_db_checksum_last_failure` (Rejected) SQL capability 'function.pg_stat_get_db_checksum_last_failure' is unavailable for MsSqlServer.
- `function.pg_stat_get_db_conflict_all` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_all' is unavailable for MsSqlServer.
- `function.pg_stat_get_db_conflict_bufferpin` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_bufferpin' is unavailable for MsSqlServer.
- `function.pg_stat_get_db_conflict_lock` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_lock' is unavailable for MsSqlServer.
- `function.pg_stat_get_db_conflict_logicalslot` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_logicalslot' is unavailable for MsSqlServer.
- `function.pg_stat_get_db_conflict_snapshot` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_snapshot' is unavailable for MsSqlServer.
- `function.pg_stat_get_db_conflict_startup_deadlock` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_startup_deadlock' is unavailable for MsSqlServer.
- `function.pg_stat_get_db_conflict_tablespace` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_tablespace' is unavailable for MsSqlServer.
- `function.pg_stat_get_db_deadlocks` (Rejected) SQL capability 'function.pg_stat_get_db_deadlocks' is unavailable for MsSqlServer.
- `function.pg_stat_get_db_idle_in_transaction_time` (Rejected) SQL capability 'function.pg_stat_get_db_idle_in_transaction_time' is unavailable for MsSqlServer.
- `function.pg_stat_get_db_numbackends` (Rejected) SQL capability 'function.pg_stat_get_db_numbackends' is unavailable for MsSqlServer.
- `function.pg_stat_get_db_session_time` (Rejected) SQL capability 'function.pg_stat_get_db_session_time' is unavailable for MsSqlServer.
- `function.pg_stat_get_db_sessions` (Rejected) SQL capability 'function.pg_stat_get_db_sessions' is unavailable for MsSqlServer.
- `function.pg_stat_get_db_sessions_abandoned` (Rejected) SQL capability 'function.pg_stat_get_db_sessions_abandoned' is unavailable for MsSqlServer.
- `function.pg_stat_get_db_sessions_fatal` (Rejected) SQL capability 'function.pg_stat_get_db_sessions_fatal' is unavailable for MsSqlServer.
- `function.pg_stat_get_db_sessions_killed` (Rejected) SQL capability 'function.pg_stat_get_db_sessions_killed' is unavailable for MsSqlServer.
- `function.pg_stat_get_db_stat_reset_time` (Rejected) SQL capability 'function.pg_stat_get_db_stat_reset_time' is unavailable for MsSqlServer.
- `function.pg_stat_get_db_temp_bytes` (Rejected) SQL capability 'function.pg_stat_get_db_temp_bytes' is unavailable for MsSqlServer.
- `function.pg_stat_get_db_temp_files` (Rejected) SQL capability 'function.pg_stat_get_db_temp_files' is unavailable for MsSqlServer.
- `function.pg_stat_get_db_tuples_deleted` (Rejected) SQL capability 'function.pg_stat_get_db_tuples_deleted' is unavailable for MsSqlServer.
- `function.pg_stat_get_db_tuples_fetched` (Rejected) SQL capability 'function.pg_stat_get_db_tuples_fetched' is unavailable for MsSqlServer.
- `function.pg_stat_get_db_tuples_inserted` (Rejected) SQL capability 'function.pg_stat_get_db_tuples_inserted' is unavailable for MsSqlServer.
- `function.pg_stat_get_db_tuples_returned` (Rejected) SQL capability 'function.pg_stat_get_db_tuples_returned' is unavailable for MsSqlServer.
- `function.pg_stat_get_db_tuples_updated` (Rejected) SQL capability 'function.pg_stat_get_db_tuples_updated' is unavailable for MsSqlServer.
- `function.pg_stat_get_db_xact_commit` (Rejected) SQL capability 'function.pg_stat_get_db_xact_commit' is unavailable for MsSqlServer.
- `function.pg_stat_get_db_xact_rollback` (Rejected) SQL capability 'function.pg_stat_get_db_xact_rollback' is unavailable for MsSqlServer.
- `function.pg_stat_get_dead_tuples` (Rejected) SQL capability 'function.pg_stat_get_dead_tuples' is unavailable for MsSqlServer.
- `function.pg_stat_get_function_calls` (Rejected) SQL capability 'function.pg_stat_get_function_calls' is unavailable for MsSqlServer.
- `function.pg_stat_get_function_self_time` (Rejected) SQL capability 'function.pg_stat_get_function_self_time' is unavailable for MsSqlServer.
- `function.pg_stat_get_function_total_time` (Rejected) SQL capability 'function.pg_stat_get_function_total_time' is unavailable for MsSqlServer.
- `function.pg_stat_get_ins_since_vacuum` (Rejected) SQL capability 'function.pg_stat_get_ins_since_vacuum' is unavailable for MsSqlServer.
- `function.pg_stat_get_last_analyze_time` (Rejected) SQL capability 'function.pg_stat_get_last_analyze_time' is unavailable for MsSqlServer.
- `function.pg_stat_get_last_autoanalyze_time` (Rejected) SQL capability 'function.pg_stat_get_last_autoanalyze_time' is unavailable for MsSqlServer.
- `function.pg_stat_get_last_autovacuum_time` (Rejected) SQL capability 'function.pg_stat_get_last_autovacuum_time' is unavailable for MsSqlServer.
- `function.pg_stat_get_last_vacuum_time` (Rejected) SQL capability 'function.pg_stat_get_last_vacuum_time' is unavailable for MsSqlServer.
- `function.pg_stat_get_lastscan` (Rejected) SQL capability 'function.pg_stat_get_lastscan' is unavailable for MsSqlServer.
- `function.pg_stat_get_live_tuples` (Rejected) SQL capability 'function.pg_stat_get_live_tuples' is unavailable for MsSqlServer.
- `function.pg_stat_get_mod_since_analyze` (Rejected) SQL capability 'function.pg_stat_get_mod_since_analyze' is unavailable for MsSqlServer.
- `function.pg_stat_get_numscans` (Rejected) SQL capability 'function.pg_stat_get_numscans' is unavailable for MsSqlServer.
- `function.pg_stat_get_snapshot_timestamp` (Rejected) SQL capability 'function.pg_stat_get_snapshot_timestamp' is unavailable for MsSqlServer.
- `function.pg_stat_get_tuples_deleted` (Rejected) SQL capability 'function.pg_stat_get_tuples_deleted' is unavailable for MsSqlServer.
- `function.pg_stat_get_tuples_fetched` (Rejected) SQL capability 'function.pg_stat_get_tuples_fetched' is unavailable for MsSqlServer.
- `function.pg_stat_get_tuples_hot_updated` (Rejected) SQL capability 'function.pg_stat_get_tuples_hot_updated' is unavailable for MsSqlServer.
- `function.pg_stat_get_tuples_inserted` (Rejected) SQL capability 'function.pg_stat_get_tuples_inserted' is unavailable for MsSqlServer.
- `function.pg_stat_get_tuples_newpage_updated` (Rejected) SQL capability 'function.pg_stat_get_tuples_newpage_updated' is unavailable for MsSqlServer.
- `function.pg_stat_get_tuples_returned` (Rejected) SQL capability 'function.pg_stat_get_tuples_returned' is unavailable for MsSqlServer.
- `function.pg_stat_get_tuples_updated` (Rejected) SQL capability 'function.pg_stat_get_tuples_updated' is unavailable for MsSqlServer.
- `function.pg_stat_get_vacuum_count` (Rejected) SQL capability 'function.pg_stat_get_vacuum_count' is unavailable for MsSqlServer.
- `function.pg_stat_get_xact_blocks_fetched` (Rejected) SQL capability 'function.pg_stat_get_xact_blocks_fetched' is unavailable for MsSqlServer.
- `function.pg_stat_get_xact_blocks_hit` (Rejected) SQL capability 'function.pg_stat_get_xact_blocks_hit' is unavailable for MsSqlServer.
- `function.pg_stat_get_xact_function_calls` (Rejected) SQL capability 'function.pg_stat_get_xact_function_calls' is unavailable for MsSqlServer.
- `function.pg_stat_get_xact_function_self_time` (Rejected) SQL capability 'function.pg_stat_get_xact_function_self_time' is unavailable for MsSqlServer.
- `function.pg_stat_get_xact_function_total_time` (Rejected) SQL capability 'function.pg_stat_get_xact_function_total_time' is unavailable for MsSqlServer.
- `function.pg_stat_get_xact_numscans` (Rejected) SQL capability 'function.pg_stat_get_xact_numscans' is unavailable for MsSqlServer.
- `function.pg_stat_get_xact_tuples_deleted` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_deleted' is unavailable for MsSqlServer.
- `function.pg_stat_get_xact_tuples_fetched` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_fetched' is unavailable for MsSqlServer.
- `function.pg_stat_get_xact_tuples_hot_updated` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_hot_updated' is unavailable for MsSqlServer.
- `function.pg_stat_get_xact_tuples_inserted` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_inserted' is unavailable for MsSqlServer.
- `function.pg_stat_get_xact_tuples_newpage_updated` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_newpage_updated' is unavailable for MsSqlServer.
- `function.pg_stat_get_xact_tuples_returned` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_returned' is unavailable for MsSqlServer.
- `function.pg_stat_get_xact_tuples_updated` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_updated' is unavailable for MsSqlServer.
- `function.pg_statistics_obj_is_visible` (Rejected) SQL capability 'function.pg_statistics_obj_is_visible' is unavailable for MsSqlServer.
- `function.pg_table_is_visible` (Rejected) SQL capability 'function.pg_table_is_visible' is unavailable for MsSqlServer.
- `function.pg_table_size` (Rejected) SQL capability 'function.pg_table_size' is unavailable for MsSqlServer.
- `function.pg_tablespace_size` (Rejected) SQL capability 'function.pg_tablespace_size' is unavailable for MsSqlServer.
- `function.pg_total_relation_size` (Rejected) SQL capability 'function.pg_total_relation_size' is unavailable for MsSqlServer.
- `function.pg_trigger_depth` (Rejected) SQL capability 'function.pg_trigger_depth' is unavailable for MsSqlServer.
- `function.pg_ts_config_is_visible` (Rejected) SQL capability 'function.pg_ts_config_is_visible' is unavailable for MsSqlServer.
- `function.pg_ts_dict_is_visible` (Rejected) SQL capability 'function.pg_ts_dict_is_visible' is unavailable for MsSqlServer.
- `function.pg_ts_parser_is_visible` (Rejected) SQL capability 'function.pg_ts_parser_is_visible' is unavailable for MsSqlServer.
- `function.pg_ts_template_is_visible` (Rejected) SQL capability 'function.pg_ts_template_is_visible' is unavailable for MsSqlServer.
- `function.pg_type_is_visible` (Rejected) SQL capability 'function.pg_type_is_visible' is unavailable for MsSqlServer.
- `function.pg_typeof` (Rejected) SQL capability 'function.pg_typeof' is unavailable for MsSqlServer.
- `function.pg_visible_in_snapshot` (Rejected) SQL capability 'function.pg_visible_in_snapshot' is unavailable for MsSqlServer.
- `function.pg_wal_lsn_diff` (Rejected) SQL capability 'function.pg_wal_lsn_diff' is unavailable for MsSqlServer.
- `function.pg_walfile_name` (Rejected) SQL capability 'function.pg_walfile_name' is unavailable for MsSqlServer.
- `function.phraseto_tsquery` (Rejected) SQL capability 'function.phraseto_tsquery' is unavailable for MsSqlServer.
- `function.pi` (Supported) Native-only PI accepts 0 argument(s). Types and semantics follow the server.
- `function.plainto_tsquery` (Rejected) SQL capability 'function.plainto_tsquery' is unavailable for MsSqlServer.
- `function.point` (Rejected) SQL capability 'function.point' is unavailable for MsSqlServer.
- `function.polygon` (Rejected) SQL capability 'function.polygon' is unavailable for MsSqlServer.
- `function.popen` (Rejected) SQL capability 'function.popen' is unavailable for MsSqlServer.
- `function.position` (Rejected) POSITION source syntax is unavailable for this provider. Canonical two-argument searches use its native equivalent.
- `function.pow` (Rejected) SQL capability 'function.pow' is unavailable for MsSqlServer.
- `function.power` (Supported) Native-only POWER accepts 2 argument(s). Types and semantics follow the server.
- `function.printf` (Rejected) SQL capability 'function.printf' is unavailable for MsSqlServer.
- `function.ps_current_thread_id` (Rejected) SQL capability 'function.ps_current_thread_id' is unavailable for MsSqlServer.
- `function.ps_thread_id` (Rejected) SQL capability 'function.ps_thread_id' is unavailable for MsSqlServer.
- `function.qualified` (Supported) Provider-native qualified function identifiers preserve database/schema/package qualification for same-provider compilation. Cross-provider namespace identity remains fail-closed rather than being silently reinterpreted.
- `function.quantize` (Rejected) SQL capability 'function.quantize' is unavailable for MsSqlServer.
- `function.querytree` (Rejected) SQL capability 'function.querytree' is unavailable for MsSqlServer.
- `function.quote` (Rejected) SQL capability 'function.quote' is unavailable for MsSqlServer.
- `function.quote_ident` (Rejected) SQL capability 'function.quote_ident' is unavailable for MsSqlServer.
- `function.quote_literal` (Rejected) SQL capability 'function.quote_literal' is unavailable for MsSqlServer.
- `function.quote_nullable` (Rejected) SQL capability 'function.quote_nullable' is unavailable for MsSqlServer.
- `function.quoted_identifier` (Supported) Provider-native quoted function identifiers preserve per-part quote intent and case-sensitive identity for same-provider compilation. Cross-provider quoted function identity remains fail-closed because delimiter, case-folding, and namespace semantics are provider-bound.
- `function.quotename` (Supported) Native-only QUOTENAME accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.radians` (Supported) Native-only RADIANS accepts 1 argument(s). Types and semantics follow the server.
- `function.radius` (Rejected) SQL capability 'function.radius' is unavailable for MsSqlServer.
- `function.random_bytes` (Rejected) SQL capability 'function.random_bytes' is unavailable for MsSqlServer.
- `function.randomblob` (Rejected) SQL capability 'function.randomblob' is unavailable for MsSqlServer.
- `function.range_agg` (Rejected) SQL capability 'function.range_agg' is unavailable for MsSqlServer.
- `function.range_intersect_agg` (Rejected) SQL capability 'function.range_intersect_agg' is unavailable for MsSqlServer.
- `function.range_merge` (Rejected) SQL capability 'function.range_merge' is unavailable for MsSqlServer.
- `function.rank` (Supported) Core models RANK as a Window function with 0 to 0 arguments. Argument, window and provider restrictions still apply.
- `function.raw_to_uuid` (Rejected) SQL capability 'function.raw_to_uuid' is unavailable for MsSqlServer.
- `function.rawtohex` (Rejected) SQL capability 'function.rawtohex' is unavailable for MsSqlServer.
- `function.rawtonhex` (Rejected) SQL capability 'function.rawtonhex' is unavailable for MsSqlServer.
- `function.rdb$role_in_use` (Rejected) SQL capability 'function.rdb$role_in_use' is unavailable for MsSqlServer.
- `function.regexp_count` (Rejected) SQL capability 'function.regexp_count' is unavailable for MsSqlServer.
- `function.regexp_instr` (Rejected) SQL capability 'function.regexp_instr' is unavailable for MsSqlServer.
- `function.regexp_match` (Rejected) SQL capability 'function.regexp_match' is unavailable for MsSqlServer.
- `function.regexp_replace` (Rejected) SQL capability 'function.regexp_replace' is unavailable for MsSqlServer.
- `function.regexp_split_to_array` (Rejected) SQL capability 'function.regexp_split_to_array' is unavailable for MsSqlServer.
- `function.regexp_substr` (Rejected) SQL capability 'function.regexp_substr' is unavailable for MsSqlServer.
- `function.regr_avgx` (Rejected) SQL capability 'function.regr_avgx' is unavailable for MsSqlServer.
- `function.regr_avgy` (Rejected) SQL capability 'function.regr_avgy' is unavailable for MsSqlServer.
- `function.regr_count` (Rejected) SQL capability 'function.regr_count' is unavailable for MsSqlServer.
- `function.regr_intercept` (Rejected) SQL capability 'function.regr_intercept' is unavailable for MsSqlServer.
- `function.regr_r2` (Rejected) SQL capability 'function.regr_r2' is unavailable for MsSqlServer.
- `function.regr_slope` (Rejected) SQL capability 'function.regr_slope' is unavailable for MsSqlServer.
- `function.regr_sxx` (Rejected) SQL capability 'function.regr_sxx' is unavailable for MsSqlServer.
- `function.regr_sxy` (Rejected) SQL capability 'function.regr_sxy' is unavailable for MsSqlServer.
- `function.regr_syy` (Rejected) SQL capability 'function.regr_syy' is unavailable for MsSqlServer.
- `function.remainder` (Rejected) SQL capability 'function.remainder' is unavailable for MsSqlServer.
- `function.replace` (Supported) Native-only REPLACE accepts three arguments. Oracle also accepts two. Cross-provider collation, NULL and truncation semantics are not guaranteed.
- `function.reverse` (Supported) Native-only REVERSE accepts 1 argument(s). Types and semantics follow the server.
- `function.right` (Supported) Native-only RIGHT accepts 2 argument(s). Types and semantics follow the server.
- `function.right_shift` (Rejected) SQL capability 'function.right_shift' requires SQL Server 2022+.
- `function.roles_graphml` (Rejected) SQL capability 'function.roles_graphml' is unavailable for MsSqlServer.
- `function.round` (Supported) Core models ROUND as a Scalar function with 1 to 2 arguments. Argument, window and provider restrictions still apply.
- `function.round.one_argument` (Translated) One-argument ROUND uses an explicit zero scale on SQL Server. Numeric result types and tie handling follow the target.
- `function.round_ties_to_even` (Rejected) SQL capability 'function.round_ties_to_even' is unavailable for MsSqlServer.
- `function.row_number` (Supported) Core models ROW_NUMBER as a Window function with 0 to 0 arguments. Argument, window and provider restrictions still apply.
- `function.row_security_active` (Rejected) SQL capability 'function.row_security_active' is unavailable for MsSqlServer.
- `function.rowidtochar` (Rejected) SQL capability 'function.rowidtochar' is unavailable for MsSqlServer.
- `function.rowidtonchar` (Rejected) SQL capability 'function.rowidtonchar' is unavailable for MsSqlServer.
- `function.rpad` (Rejected) SQL capability 'function.rpad' is unavailable for MsSqlServer.
- `function.rtrim` (Supported) Core models RTRIM as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.scale` (Rejected) SQL capability 'function.scale' is unavailable for MsSqlServer.
- `function.sec_to_time` (Rejected) SQL capability 'function.sec_to_time' is unavailable for MsSqlServer.
- `function.session_user` (Rejected) SQL capability 'function.session_user' is unavailable for MsSqlServer.
- `function.set_bit` (Rejected) SQL capability 'function.set_bit' requires SQL Server 2022+.
- `function.set_byte` (Rejected) SQL capability 'function.set_byte' is unavailable for MsSqlServer.
- `function.set_masklen` (Rejected) SQL capability 'function.set_masklen' is unavailable for MsSqlServer.
- `function.setweight` (Rejected) SQL capability 'function.setweight' is unavailable for MsSqlServer.
- `function.sha` (Rejected) SQL capability 'function.sha' is unavailable for MsSqlServer.
- `function.sha1` (Rejected) SQL capability 'function.sha1' is unavailable for MsSqlServer.
- `function.sha2` (Rejected) SQL capability 'function.sha2' is unavailable for MsSqlServer.
- `function.sha224` (Rejected) SQL capability 'function.sha224' is unavailable for MsSqlServer.
- `function.sha256` (Rejected) SQL capability 'function.sha256' is unavailable for MsSqlServer.
- `function.sha384` (Rejected) SQL capability 'function.sha384' is unavailable for MsSqlServer.
- `function.sha512` (Rejected) SQL capability 'function.sha512' is unavailable for MsSqlServer.
- `function.shobj_description` (Rejected) SQL capability 'function.shobj_description' is unavailable for MsSqlServer.
- `function.sign` (Supported) Native-only SIGN accepts 1 argument(s). Types and semantics follow the server.
- `function.similar_to_escape` (Rejected) SQL capability 'function.similar_to_escape' is unavailable for MsSqlServer.
- `function.sin` (Supported) Core models SIN as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.sind` (Rejected) SQL capability 'function.sind' is unavailable for MsSqlServer.
- `function.sinh` (Rejected) SQL capability 'function.sinh' is unavailable for MsSqlServer.
- `function.skewness_pop` (Rejected) SQL capability 'function.skewness_pop' is unavailable for MsSqlServer.
- `function.skewness_samp` (Rejected) SQL capability 'function.skewness_samp' is unavailable for MsSqlServer.
- `function.slope` (Rejected) SQL capability 'function.slope' is unavailable for MsSqlServer.
- `function.soundex` (Supported) Native-only SOUNDEX accepts 1 argument(s). Types and semantics follow the server.
- `function.space` (Supported) Native-only SPACE accepts 1 argument(s). Types and semantics follow the server.
- `function.split_part` (Rejected) SQL capability 'function.split_part' is unavailable for MsSqlServer.
- `function.sqlite_compileoption_get` (Rejected) SQL capability 'function.sqlite_compileoption_get' is unavailable for MsSqlServer.
- `function.sqlite_compileoption_used` (Rejected) SQL capability 'function.sqlite_compileoption_used' is unavailable for MsSqlServer.
- `function.sqlite_source_id` (Rejected) SQL capability 'function.sqlite_source_id' is unavailable for MsSqlServer.
- `function.sqlite_version` (Rejected) SQL capability 'function.sqlite_version' is unavailable for MsSqlServer.
- `function.sqrt` (Supported) Core models SQRT as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.square` (Supported) Native-only SQUARE accepts 1 argument(s). Types and semantics follow the server.
- `function.st_area` (Rejected) SQL capability 'function.st_area' is unavailable for MsSqlServer.
- `function.st_asbinary` (Rejected) SQL capability 'function.st_asbinary' is unavailable for MsSqlServer.
- `function.st_asgeojson` (Rejected) SQL capability 'function.st_asgeojson' is unavailable for MsSqlServer.
- `function.st_astext` (Rejected) SQL capability 'function.st_astext' is unavailable for MsSqlServer.
- `function.st_aswkb` (Rejected) SQL capability 'function.st_aswkb' is unavailable for MsSqlServer.
- `function.st_aswkt` (Rejected) SQL capability 'function.st_aswkt' is unavailable for MsSqlServer.
- `function.st_buffer` (Rejected) SQL capability 'function.st_buffer' is unavailable for MsSqlServer.
- `function.st_buffer_strategy` (Rejected) SQL capability 'function.st_buffer_strategy' is unavailable for MsSqlServer.
- `function.st_centroid` (Rejected) SQL capability 'function.st_centroid' is unavailable for MsSqlServer.
- `function.st_collect` (Rejected) SQL capability 'function.st_collect' is unavailable for MsSqlServer.
- `function.st_contains` (Rejected) SQL capability 'function.st_contains' is unavailable for MsSqlServer.
- `function.st_convexhull` (Rejected) SQL capability 'function.st_convexhull' is unavailable for MsSqlServer.
- `function.st_crosses` (Rejected) SQL capability 'function.st_crosses' is unavailable for MsSqlServer.
- `function.st_difference` (Rejected) SQL capability 'function.st_difference' is unavailable for MsSqlServer.
- `function.st_dimension` (Rejected) SQL capability 'function.st_dimension' is unavailable for MsSqlServer.
- `function.st_disjoint` (Rejected) SQL capability 'function.st_disjoint' is unavailable for MsSqlServer.
- `function.st_distance` (Rejected) SQL capability 'function.st_distance' is unavailable for MsSqlServer.
- `function.st_distance_sphere` (Rejected) SQL capability 'function.st_distance_sphere' is unavailable for MsSqlServer.
- `function.st_endpoint` (Rejected) SQL capability 'function.st_endpoint' is unavailable for MsSqlServer.
- `function.st_envelope` (Rejected) SQL capability 'function.st_envelope' is unavailable for MsSqlServer.
- `function.st_equals` (Rejected) SQL capability 'function.st_equals' is unavailable for MsSqlServer.
- `function.st_exteriorring` (Rejected) SQL capability 'function.st_exteriorring' is unavailable for MsSqlServer.
- `function.st_frechetdistance` (Rejected) SQL capability 'function.st_frechetdistance' is unavailable for MsSqlServer.
- `function.st_geohash` (Rejected) SQL capability 'function.st_geohash' is unavailable for MsSqlServer.
- `function.st_geomcollfromtext` (Rejected) SQL capability 'function.st_geomcollfromtext' is unavailable for MsSqlServer.
- `function.st_geomcollfromtxt` (Rejected) SQL capability 'function.st_geomcollfromtxt' is unavailable for MsSqlServer.
- `function.st_geomcollfromwkb` (Rejected) SQL capability 'function.st_geomcollfromwkb' is unavailable for MsSqlServer.
- `function.st_geometrycollectionfromtext` (Rejected) SQL capability 'function.st_geometrycollectionfromtext' is unavailable for MsSqlServer.
- `function.st_geometrycollectionfromwkb` (Rejected) SQL capability 'function.st_geometrycollectionfromwkb' is unavailable for MsSqlServer.
- `function.st_geometryfromtext` (Rejected) SQL capability 'function.st_geometryfromtext' is unavailable for MsSqlServer.
- `function.st_geometryfromwkb` (Rejected) SQL capability 'function.st_geometryfromwkb' is unavailable for MsSqlServer.
- `function.st_geometryn` (Rejected) SQL capability 'function.st_geometryn' is unavailable for MsSqlServer.
- `function.st_geometrytype` (Rejected) SQL capability 'function.st_geometrytype' is unavailable for MsSqlServer.
- `function.st_geomfromgeojson` (Rejected) SQL capability 'function.st_geomfromgeojson' is unavailable for MsSqlServer.
- `function.st_geomfromtext` (Rejected) SQL capability 'function.st_geomfromtext' is unavailable for MsSqlServer.
- `function.st_geomfromwkb` (Rejected) SQL capability 'function.st_geomfromwkb' is unavailable for MsSqlServer.
- `function.st_hausdorffdistance` (Rejected) SQL capability 'function.st_hausdorffdistance' is unavailable for MsSqlServer.
- `function.st_interiorringn` (Rejected) SQL capability 'function.st_interiorringn' is unavailable for MsSqlServer.
- `function.st_intersection` (Rejected) SQL capability 'function.st_intersection' is unavailable for MsSqlServer.
- `function.st_intersects` (Rejected) SQL capability 'function.st_intersects' is unavailable for MsSqlServer.
- `function.st_isclosed` (Rejected) SQL capability 'function.st_isclosed' is unavailable for MsSqlServer.
- `function.st_isempty` (Rejected) SQL capability 'function.st_isempty' is unavailable for MsSqlServer.
- `function.st_issimple` (Rejected) SQL capability 'function.st_issimple' is unavailable for MsSqlServer.
- `function.st_isvalid` (Rejected) SQL capability 'function.st_isvalid' is unavailable for MsSqlServer.
- `function.st_latfromgeohash` (Rejected) SQL capability 'function.st_latfromgeohash' is unavailable for MsSqlServer.
- `function.st_latitude` (Rejected) SQL capability 'function.st_latitude' is unavailable for MsSqlServer.
- `function.st_length` (Rejected) SQL capability 'function.st_length' is unavailable for MsSqlServer.
- `function.st_linefromtext` (Rejected) SQL capability 'function.st_linefromtext' is unavailable for MsSqlServer.
- `function.st_linefromwkb` (Rejected) SQL capability 'function.st_linefromwkb' is unavailable for MsSqlServer.
- `function.st_lineinterpolatepoint` (Rejected) SQL capability 'function.st_lineinterpolatepoint' is unavailable for MsSqlServer.
- `function.st_lineinterpolatepoints` (Rejected) SQL capability 'function.st_lineinterpolatepoints' is unavailable for MsSqlServer.
- `function.st_linestringfromtext` (Rejected) SQL capability 'function.st_linestringfromtext' is unavailable for MsSqlServer.
- `function.st_linestringfromwkb` (Rejected) SQL capability 'function.st_linestringfromwkb' is unavailable for MsSqlServer.
- `function.st_longfromgeohash` (Rejected) SQL capability 'function.st_longfromgeohash' is unavailable for MsSqlServer.
- `function.st_longitude` (Rejected) SQL capability 'function.st_longitude' is unavailable for MsSqlServer.
- `function.st_makeenvelope` (Rejected) SQL capability 'function.st_makeenvelope' is unavailable for MsSqlServer.
- `function.st_mlinefromtext` (Rejected) SQL capability 'function.st_mlinefromtext' is unavailable for MsSqlServer.
- `function.st_mlinefromwkb` (Rejected) SQL capability 'function.st_mlinefromwkb' is unavailable for MsSqlServer.
- `function.st_mpointfromtext` (Rejected) SQL capability 'function.st_mpointfromtext' is unavailable for MsSqlServer.
- `function.st_mpointfromwkb` (Rejected) SQL capability 'function.st_mpointfromwkb' is unavailable for MsSqlServer.
- `function.st_mpolyfromtext` (Rejected) SQL capability 'function.st_mpolyfromtext' is unavailable for MsSqlServer.
- `function.st_mpolyfromwkb` (Rejected) SQL capability 'function.st_mpolyfromwkb' is unavailable for MsSqlServer.
- `function.st_multilinestringfromtext` (Rejected) SQL capability 'function.st_multilinestringfromtext' is unavailable for MsSqlServer.
- `function.st_multilinestringfromwkb` (Rejected) SQL capability 'function.st_multilinestringfromwkb' is unavailable for MsSqlServer.
- `function.st_multipointfromtext` (Rejected) SQL capability 'function.st_multipointfromtext' is unavailable for MsSqlServer.
- `function.st_multipointfromwkb` (Rejected) SQL capability 'function.st_multipointfromwkb' is unavailable for MsSqlServer.
- `function.st_multipolygonfromtext` (Rejected) SQL capability 'function.st_multipolygonfromtext' is unavailable for MsSqlServer.
- `function.st_multipolygonfromwkb` (Rejected) SQL capability 'function.st_multipolygonfromwkb' is unavailable for MsSqlServer.
- `function.st_numgeometries` (Rejected) SQL capability 'function.st_numgeometries' is unavailable for MsSqlServer.
- `function.st_numinteriorring` (Rejected) SQL capability 'function.st_numinteriorring' is unavailable for MsSqlServer.
- `function.st_numinteriorrings` (Rejected) SQL capability 'function.st_numinteriorrings' is unavailable for MsSqlServer.
- `function.st_numpoints` (Rejected) SQL capability 'function.st_numpoints' is unavailable for MsSqlServer.
- `function.st_overlaps` (Rejected) SQL capability 'function.st_overlaps' is unavailable for MsSqlServer.
- `function.st_pointatdistance` (Rejected) SQL capability 'function.st_pointatdistance' is unavailable for MsSqlServer.
- `function.st_pointfromgeohash` (Rejected) SQL capability 'function.st_pointfromgeohash' is unavailable for MsSqlServer.
- `function.st_pointfromtext` (Rejected) SQL capability 'function.st_pointfromtext' is unavailable for MsSqlServer.
- `function.st_pointfromwkb` (Rejected) SQL capability 'function.st_pointfromwkb' is unavailable for MsSqlServer.
- `function.st_pointn` (Rejected) SQL capability 'function.st_pointn' is unavailable for MsSqlServer.
- `function.st_polyfromtext` (Rejected) SQL capability 'function.st_polyfromtext' is unavailable for MsSqlServer.
- `function.st_polyfromwkb` (Rejected) SQL capability 'function.st_polyfromwkb' is unavailable for MsSqlServer.
- `function.st_polygonfromtext` (Rejected) SQL capability 'function.st_polygonfromtext' is unavailable for MsSqlServer.
- `function.st_polygonfromwkb` (Rejected) SQL capability 'function.st_polygonfromwkb' is unavailable for MsSqlServer.
- `function.st_simplify` (Rejected) SQL capability 'function.st_simplify' is unavailable for MsSqlServer.
- `function.st_srid` (Rejected) SQL capability 'function.st_srid' is unavailable for MsSqlServer.
- `function.st_startpoint` (Rejected) SQL capability 'function.st_startpoint' is unavailable for MsSqlServer.
- `function.st_swapxy` (Rejected) SQL capability 'function.st_swapxy' is unavailable for MsSqlServer.
- `function.st_symdifference` (Rejected) SQL capability 'function.st_symdifference' is unavailable for MsSqlServer.
- `function.st_touches` (Rejected) SQL capability 'function.st_touches' is unavailable for MsSqlServer.
- `function.st_transform` (Rejected) SQL capability 'function.st_transform' is unavailable for MsSqlServer.
- `function.st_union` (Rejected) SQL capability 'function.st_union' is unavailable for MsSqlServer.
- `function.st_validate` (Rejected) SQL capability 'function.st_validate' is unavailable for MsSqlServer.
- `function.st_within` (Rejected) SQL capability 'function.st_within' is unavailable for MsSqlServer.
- `function.st_x` (Rejected) SQL capability 'function.st_x' is unavailable for MsSqlServer.
- `function.st_y` (Rejected) SQL capability 'function.st_y' is unavailable for MsSqlServer.
- `function.standard_hash` (Rejected) SQL capability 'function.standard_hash' is unavailable for MsSqlServer.
- `function.starts_with` (Rejected) SQL capability 'function.starts_with' is unavailable for MsSqlServer.
- `function.statement_digest` (Rejected) SQL capability 'function.statement_digest' is unavailable for MsSqlServer.
- `function.statement_digest_text` (Rejected) SQL capability 'function.statement_digest_text' is unavailable for MsSqlServer.
- `function.statement_timestamp` (Rejected) SQL capability 'function.statement_timestamp' is unavailable for MsSqlServer.
- `function.stats_mode` (Rejected) SQL capability 'function.stats_mode' is unavailable for MsSqlServer.
- `function.std` (Rejected) SQL capability 'function.std' is unavailable for MsSqlServer.
- `function.stddev` (Rejected) SQL capability 'function.stddev' is unavailable for MsSqlServer.
- `function.stddev_pop` (Rejected) SQL capability 'function.stddev_pop' is unavailable for MsSqlServer.
- `function.stddev_samp` (Rejected) SQL capability 'function.stddev_samp' is unavailable for MsSqlServer.
- `function.stdev` (Supported) Native-only STDEV accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.stdevp` (Supported) Native-only STDEVP accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.str_to_date` (Rejected) SQL capability 'function.str_to_date' is unavailable for MsSqlServer.
- `function.strcmp` (Rejected) SQL capability 'function.strcmp' is unavailable for MsSqlServer.
- `function.strftime` (Rejected) SQL capability 'function.strftime' is unavailable for MsSqlServer.
- `function.string_escape` (Supported) Native-only STRING_ESCAPE accepts 2 argument(s). Types and semantics follow the server.
- `function.string_to_array` (Rejected) SQL capability 'function.string_to_array' is unavailable for MsSqlServer.
- `function.strip` (Rejected) SQL capability 'function.strip' is unavailable for MsSqlServer.
- `function.stuff` (Supported) Native-only STUFF accepts 4 argument(s). Types and semantics follow the server.
- `function.subdate` (Rejected) SQL capability 'function.subdate' is unavailable for MsSqlServer.
- `function.substr` (Rejected) SQL capability 'function.substr' is unavailable for MsSqlServer.
- `function.substr2` (Rejected) SQL capability 'function.substr2' is unavailable for MsSqlServer.
- `function.substr4` (Rejected) SQL capability 'function.substr4' is unavailable for MsSqlServer.
- `function.substrb` (Rejected) SQL capability 'function.substrb' is unavailable for MsSqlServer.
- `function.substrc` (Rejected) SQL capability 'function.substrc' is unavailable for MsSqlServer.
- `function.substring` (Supported) Native-only SUBSTRING accepts 3 argument(s). Types and semantics follow the server.
- `function.substring_index` (Rejected) SQL capability 'function.substring_index' is unavailable for MsSqlServer.
- `function.subtime` (Rejected) SQL capability 'function.subtime' is unavailable for MsSqlServer.
- `function.subtype` (Rejected) SQL capability 'function.subtype' is unavailable for MsSqlServer.
- `function.sum` (Supported) Core models SUM as a Aggregate function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.sys_context` (Rejected) SQL capability 'function.sys_context' is unavailable for MsSqlServer.
- `function.sys_extract_utc` (Rejected) SQL capability 'function.sys_extract_utc' is unavailable for MsSqlServer.
- `function.sys_guid` (Rejected) SQL capability 'function.sys_guid' is unavailable for MsSqlServer.
- `function.system_user` (Rejected) SQL capability 'function.system_user' is unavailable for MsSqlServer.
- `function.tan` (Supported) Core models TAN as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.tand` (Rejected) SQL capability 'function.tand' is unavailable for MsSqlServer.
- `function.tanh` (Rejected) SQL capability 'function.tanh' is unavailable for MsSqlServer.
- `function.text` (Rejected) SQL capability 'function.text' is unavailable for MsSqlServer.
- `function.text_larger` (Rejected) SQL capability 'function.text_larger' is unavailable for MsSqlServer.
- `function.text_smaller` (Rejected) SQL capability 'function.text_smaller' is unavailable for MsSqlServer.
- `function.textlen` (Rejected) SQL capability 'function.textlen' is unavailable for MsSqlServer.
- `function.time` (Rejected) SQL capability 'function.time' is unavailable for MsSqlServer.
- `function.time_format` (Rejected) SQL capability 'function.time_format' is unavailable for MsSqlServer.
- `function.time_larger` (Rejected) SQL capability 'function.time_larger' is unavailable for MsSqlServer.
- `function.time_smaller` (Rejected) SQL capability 'function.time_smaller' is unavailable for MsSqlServer.
- `function.time_to_sec` (Rejected) SQL capability 'function.time_to_sec' is unavailable for MsSqlServer.
- `function.timediff` (Rejected) SQL capability 'function.timediff' is unavailable for MsSqlServer.
- `function.timeofday` (Rejected) SQL capability 'function.timeofday' is unavailable for MsSqlServer.
- `function.timestamp` (Rejected) SQL capability 'function.timestamp' is unavailable for MsSqlServer.
- `function.timestamp_larger` (Rejected) SQL capability 'function.timestamp_larger' is unavailable for MsSqlServer.
- `function.timestamp_smaller` (Rejected) SQL capability 'function.timestamp_smaller' is unavailable for MsSqlServer.
- `function.timestamptz` (Rejected) SQL capability 'function.timestamptz' is unavailable for MsSqlServer.
- `function.timestamptz_larger` (Rejected) SQL capability 'function.timestamptz_larger' is unavailable for MsSqlServer.
- `function.timestamptz_smaller` (Rejected) SQL capability 'function.timestamptz_smaller' is unavailable for MsSqlServer.
- `function.timetz_larger` (Rejected) SQL capability 'function.timetz_larger' is unavailable for MsSqlServer.
- `function.timetz_smaller` (Rejected) SQL capability 'function.timetz_smaller' is unavailable for MsSqlServer.
- `function.timezone` (Rejected) SQL capability 'function.timezone' is unavailable for MsSqlServer.
- `function.to_ascii` (Rejected) SQL capability 'function.to_ascii' is unavailable for MsSqlServer.
- `function.to_base64` (Rejected) SQL capability 'function.to_base64' is unavailable for MsSqlServer.
- `function.to_bin` (Rejected) SQL capability 'function.to_bin' is unavailable for MsSqlServer.
- `function.to_binary_double` (Rejected) SQL capability 'function.to_binary_double' is unavailable for MsSqlServer.
- `function.to_binary_float` (Rejected) SQL capability 'function.to_binary_float' is unavailable for MsSqlServer.
- `function.to_blob` (Rejected) SQL capability 'function.to_blob' is unavailable for MsSqlServer.
- `function.to_boolean` (Rejected) SQL capability 'function.to_boolean' is unavailable for MsSqlServer.
- `function.to_char` (Rejected) SQL capability 'function.to_char' is unavailable for MsSqlServer.
- `function.to_clob` (Rejected) SQL capability 'function.to_clob' is unavailable for MsSqlServer.
- `function.to_days` (Rejected) SQL capability 'function.to_days' is unavailable for MsSqlServer.
- `function.to_dsinterval` (Rejected) SQL capability 'function.to_dsinterval' is unavailable for MsSqlServer.
- `function.to_hex` (Rejected) SQL capability 'function.to_hex' is unavailable for MsSqlServer.
- `function.to_json` (Rejected) SQL capability 'function.to_json' is unavailable for MsSqlServer.
- `function.to_jsonb` (Rejected) SQL capability 'function.to_jsonb' is unavailable for MsSqlServer.
- `function.to_multi_byte` (Rejected) SQL capability 'function.to_multi_byte' is unavailable for MsSqlServer.
- `function.to_nchar` (Rejected) SQL capability 'function.to_nchar' is unavailable for MsSqlServer.
- `function.to_nclob` (Rejected) SQL capability 'function.to_nclob' is unavailable for MsSqlServer.
- `function.to_number` (Rejected) SQL capability 'function.to_number' is unavailable for MsSqlServer.
- `function.to_oct` (Rejected) SQL capability 'function.to_oct' is unavailable for MsSqlServer.
- `function.to_regclass` (Rejected) SQL capability 'function.to_regclass' is unavailable for MsSqlServer.
- `function.to_regcollation` (Rejected) SQL capability 'function.to_regcollation' is unavailable for MsSqlServer.
- `function.to_regnamespace` (Rejected) SQL capability 'function.to_regnamespace' is unavailable for MsSqlServer.
- `function.to_regoper` (Rejected) SQL capability 'function.to_regoper' is unavailable for MsSqlServer.
- `function.to_regoperator` (Rejected) SQL capability 'function.to_regoperator' is unavailable for MsSqlServer.
- `function.to_regproc` (Rejected) SQL capability 'function.to_regproc' is unavailable for MsSqlServer.
- `function.to_regprocedure` (Rejected) SQL capability 'function.to_regprocedure' is unavailable for MsSqlServer.
- `function.to_regrole` (Rejected) SQL capability 'function.to_regrole' is unavailable for MsSqlServer.
- `function.to_regtype` (Rejected) SQL capability 'function.to_regtype' is unavailable for MsSqlServer.
- `function.to_regtypemod` (Rejected) SQL capability 'function.to_regtypemod' is unavailable for MsSqlServer.
- `function.to_seconds` (Rejected) SQL capability 'function.to_seconds' is unavailable for MsSqlServer.
- `function.to_single_byte` (Rejected) SQL capability 'function.to_single_byte' is unavailable for MsSqlServer.
- `function.to_timestamp` (Rejected) SQL capability 'function.to_timestamp' is unavailable for MsSqlServer.
- `function.to_timestamp_tz` (Rejected) SQL capability 'function.to_timestamp_tz' is unavailable for MsSqlServer.
- `function.to_tsquery` (Rejected) SQL capability 'function.to_tsquery' is unavailable for MsSqlServer.
- `function.to_tsvector` (Rejected) SQL capability 'function.to_tsvector' is unavailable for MsSqlServer.
- `function.to_utc_timestamp_tz` (Rejected) SQL capability 'function.to_utc_timestamp_tz' is unavailable for MsSqlServer.
- `function.to_yminterval` (Rejected) SQL capability 'function.to_yminterval' is unavailable for MsSqlServer.
- `function.total` (Rejected) SQL capability 'function.total' is unavailable for MsSqlServer.
- `function.total_changes` (Rejected) SQL capability 'function.total_changes' is unavailable for MsSqlServer.
- `function.totalorder` (Rejected) SQL capability 'function.totalorder' is unavailable for MsSqlServer.
- `function.transaction_timestamp` (Rejected) SQL capability 'function.transaction_timestamp' is unavailable for MsSqlServer.
- `function.translate` (Supported) Native-only TRANSLATE accepts 3 argument(s). Types and semantics follow the server.
- `function.trim` (Supported) Core models TRIM as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.trim_array` (Rejected) SQL capability 'function.trim_array' is unavailable for MsSqlServer.
- `function.trim_scale` (Rejected) SQL capability 'function.trim_scale' is unavailable for MsSqlServer.
- `function.trunc` (Rejected) SQL capability 'function.trunc' is unavailable for MsSqlServer.
- `function.ts_delete` (Rejected) SQL capability 'function.ts_delete' is unavailable for MsSqlServer.
- `function.ts_headline` (Rejected) SQL capability 'function.ts_headline' is unavailable for MsSqlServer.
- `function.ts_rank` (Rejected) SQL capability 'function.ts_rank' is unavailable for MsSqlServer.
- `function.ts_rank_cd` (Rejected) SQL capability 'function.ts_rank_cd' is unavailable for MsSqlServer.
- `function.tsmultirange` (Rejected) SQL capability 'function.tsmultirange' is unavailable for MsSqlServer.
- `function.tsquery_phrase` (Rejected) SQL capability 'function.tsquery_phrase' is unavailable for MsSqlServer.
- `function.tsrange` (Rejected) SQL capability 'function.tsrange' is unavailable for MsSqlServer.
- `function.tsrange_subdiff` (Rejected) SQL capability 'function.tsrange_subdiff' is unavailable for MsSqlServer.
- `function.tstzmultirange` (Rejected) SQL capability 'function.tstzmultirange' is unavailable for MsSqlServer.
- `function.tstzrange` (Rejected) SQL capability 'function.tstzrange' is unavailable for MsSqlServer.
- `function.tstzrange_subdiff` (Rejected) SQL capability 'function.tstzrange_subdiff' is unavailable for MsSqlServer.
- `function.tsvector_to_array` (Rejected) SQL capability 'function.tsvector_to_array' is unavailable for MsSqlServer.
- `function.txid_current_snapshot` (Rejected) SQL capability 'function.txid_current_snapshot' is unavailable for MsSqlServer.
- `function.txid_snapshot_xmax` (Rejected) SQL capability 'function.txid_snapshot_xmax' is unavailable for MsSqlServer.
- `function.txid_snapshot_xmin` (Rejected) SQL capability 'function.txid_snapshot_xmin' is unavailable for MsSqlServer.
- `function.txid_visible_in_snapshot` (Rejected) SQL capability 'function.txid_visible_in_snapshot' is unavailable for MsSqlServer.
- `function.typeof` (Rejected) SQL capability 'function.typeof' is unavailable for MsSqlServer.
- `function.tz_offset` (Rejected) SQL capability 'function.tz_offset' is unavailable for MsSqlServer.
- `function.ucase` (Rejected) SQL capability 'function.ucase' is unavailable for MsSqlServer.
- `function.uncompress` (Rejected) SQL capability 'function.uncompress' is unavailable for MsSqlServer.
- `function.uncompressed_length` (Rejected) SQL capability 'function.uncompressed_length' is unavailable for MsSqlServer.
- `function.unhex` (Rejected) SQL capability 'function.unhex' is unavailable for MsSqlServer.
- `function.unicode` (Supported) Native-only UNICODE accepts 1 argument(s). Types and semantics follow the server.
- `function.unicode_assigned` (Rejected) SQL capability 'function.unicode_assigned' is unavailable for MsSqlServer.
- `function.unicode_char` (Rejected) SQL capability 'function.unicode_char' is unavailable for MsSqlServer.
- `function.unicode_val` (Rejected) SQL capability 'function.unicode_val' is unavailable for MsSqlServer.
- `function.unicode_version` (Rejected) SQL capability 'function.unicode_version' is unavailable for MsSqlServer.
- `function.unistr` (Rejected) SQL capability 'function.unistr' is unavailable for MsSqlServer.
- `function.unistr_quote` (Rejected) SQL capability 'function.unistr_quote' is unavailable for MsSqlServer.
- `function.unix_timestamp` (Rejected) SQL capability 'function.unix_timestamp' is unavailable for MsSqlServer.
- `function.unixepoch` (Rejected) SQL capability 'function.unixepoch' is unavailable for MsSqlServer.
- `function.unlikely` (Rejected) SQL capability 'function.unlikely' is unavailable for MsSqlServer.
- `function.updatexml` (Rejected) SQL capability 'function.updatexml' is unavailable for MsSqlServer.
- `function.upper` (Supported) Core models UPPER as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.upper_inc` (Rejected) SQL capability 'function.upper_inc' is unavailable for MsSqlServer.
- `function.upper_inf` (Rejected) SQL capability 'function.upper_inf' is unavailable for MsSqlServer.
- `function.userenv` (Rejected) SQL capability 'function.userenv' is unavailable for MsSqlServer.
- `function.uuid` (Rejected) SQL capability 'function.uuid' is unavailable for MsSqlServer.
- `function.uuid_extract_timestamp` (Rejected) SQL capability 'function.uuid_extract_timestamp' is unavailable for MsSqlServer.
- `function.uuid_extract_version` (Rejected) SQL capability 'function.uuid_extract_version' is unavailable for MsSqlServer.
- `function.uuid_short` (Rejected) SQL capability 'function.uuid_short' is unavailable for MsSqlServer.
- `function.uuid_to_bin` (Rejected) SQL capability 'function.uuid_to_bin' is unavailable for MsSqlServer.
- `function.uuid_to_char` (Rejected) SQL capability 'function.uuid_to_char' is unavailable for MsSqlServer.
- `function.uuid_to_raw` (Rejected) SQL capability 'function.uuid_to_raw' is unavailable for MsSqlServer.
- `function.validate_password_strength` (Rejected) SQL capability 'function.validate_password_strength' is unavailable for MsSqlServer.
- `function.var` (Supported) Native-only VAR accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.var_pop` (Rejected) SQL capability 'function.var_pop' is unavailable for MsSqlServer.
- `function.var_samp` (Rejected) SQL capability 'function.var_samp' is unavailable for MsSqlServer.
- `function.variance` (Rejected) SQL capability 'function.variance' is unavailable for MsSqlServer.
- `function.varp` (Supported) Native-only VARP accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.vector` (Rejected) SQL capability 'function.vector' is unavailable for MsSqlServer.
- `function.vector_dimension_count` (Rejected) SQL capability 'function.vector_dimension_count' is unavailable for MsSqlServer.
- `function.vector_dimension_format` (Rejected) SQL capability 'function.vector_dimension_format' is unavailable for MsSqlServer.
- `function.vector_distance` (Rejected) SQL capability 'function.vector_distance' is unavailable for MsSqlServer.
- `function.vector_norm` (Rejected) SQL capability 'function.vector_norm' is unavailable for MsSqlServer.
- `function.vector_serialize` (Rejected) SQL capability 'function.vector_serialize' is unavailable for MsSqlServer.
- `function.version` (Rejected) SQL capability 'function.version' is unavailable for MsSqlServer.
- `function.vsize` (Rejected) SQL capability 'function.vsize' is unavailable for MsSqlServer.
- `function.websearch_to_tsquery` (Rejected) SQL capability 'function.websearch_to_tsquery' is unavailable for MsSqlServer.
- `function.weekday` (Rejected) SQL capability 'function.weekday' is unavailable for MsSqlServer.
- `function.weekofyear` (Rejected) SQL capability 'function.weekofyear' is unavailable for MsSqlServer.
- `function.width` (Rejected) SQL capability 'function.width' is unavailable for MsSqlServer.
- `function.width_bucket` (Rejected) SQL capability 'function.width_bucket' is unavailable for MsSqlServer.
- `function.xid` (Rejected) SQL capability 'function.xid' is unavailable for MsSqlServer.
- `function.xid8_larger` (Rejected) SQL capability 'function.xid8_larger' is unavailable for MsSqlServer.
- `function.xid8_smaller` (Rejected) SQL capability 'function.xid8_smaller' is unavailable for MsSqlServer.
- `function.xml` (Rejected) SQL capability 'function.xml' is unavailable for MsSqlServer.
- `function.xml_is_well_formed` (Rejected) SQL capability 'function.xml_is_well_formed' is unavailable for MsSqlServer.
- `function.xml_is_well_formed_content` (Rejected) SQL capability 'function.xml_is_well_formed_content' is unavailable for MsSqlServer.
- `function.xml_is_well_formed_document` (Rejected) SQL capability 'function.xml_is_well_formed_document' is unavailable for MsSqlServer.
- `function.xmlagg` (Rejected) SQL capability 'function.xmlagg' is unavailable for MsSqlServer.
- `function.xmlcdata` (Rejected) SQL capability 'function.xmlcdata' is unavailable for MsSqlServer.
- `function.xmlcomment` (Rejected) SQL capability 'function.xmlcomment' is unavailable for MsSqlServer.
- `function.xmlconcat` (Rejected) SQL capability 'function.xmlconcat' is unavailable for MsSqlServer.
- `function.xmltext` (Rejected) SQL capability 'function.xmltext' is unavailable for MsSqlServer.
- `function.xpath` (Rejected) SQL capability 'function.xpath' is unavailable for MsSqlServer.
- `function.xpath_exists` (Rejected) SQL capability 'function.xpath_exists' is unavailable for MsSqlServer.
- `function.yearweek` (Rejected) SQL capability 'function.yearweek' is unavailable for MsSqlServer.
- `function.zeroblob` (Rejected) SQL capability 'function.zeroblob' is unavailable for MsSqlServer.
- `join.full` (Translated) FULL JOIN follows provider capability rules.
- `join.natural` (Rejected) SQL capability 'join.natural' is not supported by target provider MsSqlServer.
- `join.right` (Translated) RIGHT JOIN follows provider capability rules.
- `join.using` (Rejected) SQL Server has no native JOIN ... USING form; lowering to ON remains fail-closed until Core proves merged-column projection semantics.
- `json.extract` (Rejected) Portable JSON extraction is provider-gated.
- `json.operator.mysql_arrow` (Rejected) MySQL JSON -> source spelling is not valid for this provider.
- `json.operator.mysql_unquoted_arrow` (Rejected) MySQL 5.7.13+ source and target profiles preserve native JSON_UNQUOTE(JSON_EXTRACT(column, constant path)) text semantics; cross-provider lowering remains rejected.
- `json.operator.postgres_arrow` (Rejected) PostgreSQL JSON -> / ->> are provider-native typed operators and remain fail-closed for cross-provider targets.
- `json.path.array_index_extract` (Rejected) Array-index JSON extraction has no declared target contract for this provider.
- `json.path.simple` (Translated) Portable JSON paths require constant paths beginning at $. Simple property chains remain portable wherever the enclosing JSON operation is supported.
- `json.set` (Translated) Portable JSON mutation is provider-gated. Array-index mutation remains fail-closed because missing/out-of-range update semantics differ across providers.
- `numeric.decimal_extended` (Translated) Extended exact decimal values use the provider exact-numeric contract.
- `operator.ilike` (Rejected) Core preserves PostgreSQL ILIKE only for PostgreSQL targets.
- `operator.is_distinct_from` (Rejected) SQL Server 2022 / ServerVersion 16.0+ emits native IS [NOT] DISTINCT FROM. Older or undeclared SQL Server targets remain fail-closed.
- `ordering.nulls` (Translated) Structured ASC NULLS FIRST and DESC NULLS LAST are canonicalized to the provider's identical native default ordering and the unsupported modifier is omitted. ASC NULLS LAST and DESC NULLS FIRST are translated with a CASE null-rank only when ORDER BY is a direct row-source column, including window ordering and nested DML SELECTs. DISTINCT statement tails, set-operation tails, projection alias references, and computed expressions remain fail-closed so Core does not duplicate arbitrary expression evaluation or violate provider ORDER BY select-list rules. Raw MySQL/SQL Server source syntax with NULLS modifiers is rejected at the source-dialect boundary.
- `ordering.ordinal` (Translated) Statement ORDER BY output positions are typed ordinals.
- `parameter.unbound` (Rejected) Unbound SQL parameters are rejected.
- `provider.source_profile` (Supported) Raw SQL compilation accepts a separate optional source runtime profile for session-dependent and version-dependent source semantics. The source profile provider must match the parsed source dialect and never authorizes target capabilities. MySQL source || is resolved as concatenation only when PIPES_AS_CONCAT or ANSI is explicitly declared; MySQL double-quoted identifiers are accepted only when ANSI_QUOTES or ANSI is explicitly declared. MySQL backslash-containing single-quoted strings and quoted identifiers use ordinary-character semantics only when NO_BACKSLASH_ESCAPES is explicitly declared; ANSI does not imply NO_BACKSLASH_ESCAPES. Under NO_BACKSLASH_ESCAPES, raw MySQL LIKE is accepted only when the source declares an explicit single-character ESCAPE clause; omitting that contract remains fail-closed rather than guessing pattern escape semantics. Raw SQL Server || source spelling remains fail-closed, including SQL Server 2025, until the Core source parser has an explicit T-SQL 17.x precedence/grammar contract. Raw SQLite RIGHT/FULL OUTER JOIN requires source ServerVersion 3.39+, raw SQLite ON CONFLICT UPSERT requires source ServerVersion 3.24+, raw SQLite RETURNING requires source ServerVersion 3.35+, and portable multi-row Firebird DSQL RETURNING requires source ServerVersion 5.0+. Absent or unrelated modes and versions remain fail-closed rather than guessing runtime semantics.
- `provider.target_profile` (Supported) Core accepts optional target runtime metadata including server version, compatibility level, session modes, and session settings. Undeclared target-profile-dependent capabilities remain fail-closed; SQL Server REGEXP_LIKE is enabled only by a declared target profile at compatibility level 170+, SQL Server canonical string concatenation requires runtime proof (ServerVersion 17.x with compatibility level 170+ emits native ||; ServerVersion 14.x+ or an explicit CONCAT_NULL_YIELDS_NULL=ON contract uses +), SQLite RIGHT/FULL OUTER JOIN requires ServerVersion 3.39+, SQLite deterministic ON CONFLICT UPSERT requires ServerVersion 3.24+, SQLite DML RETURNING requires ServerVersion 3.35+, portable multi-row Firebird DSQL RETURNING requires ServerVersion 5.0+, and conditional MySQL assured ON DUPLICATE KEY UPDATE lowering requires ServerVersion 8.0.19+ so Core can use proposed-row aliases instead of deprecated VALUES(column).
- `provider.unique_key_metadata` (Supported) Provider metadata readers inventory PRIMARY and UNIQUE conflict sources across PostgreSQL, MySQL, SQLite, SQL Server, Oracle, and Firebird. Simple enforced full-column keys are distinguishable from partial, expression/computed, prefix, disabled/invalid, or otherwise richer key shapes, and richer enforced keys remain visible instead of being filtered out. This metadata is an assurance prerequisite only; it does not by itself authorize a SQL lowering.
- `regex.match` (Rejected) SQL Server REGEXP_LIKE requires a declared target profile with ServerVersion 17.0+ and compatibility level 170 or above.
- `select.apply_join` (Supported) SQL Server native CROSS/OUTER APPLY on correlated derived SELECT; collection/TVF forms are not modeled.
- `select.basic` (Translated) SELECT/WHERE/GROUP BY/HAVING/ORDER BY and JOIN are represented structurally.
- `select.cte_definition_local` (Rejected) SQL Server has no declared portable nested-WITH-inside-a-CTE-definition contract in the Core target profile, so this shape fails closed.
- `select.cte_derived` (Rejected) Nested CTE form remains fail-closed.
- `select.cte_scalar_root` (Rejected) Nested CTE form remains fail-closed.
- `select.cte_scope` (Rejected) For PostgreSQL, MySQL, and SQLite scalar/EXISTS root CTE set queries, Core preserves correlated outer scope for outer ORDER BY/LIMIT/OFFSET when ORDER BY references only combined output names or output ordinals. Richer set-result ORDER BY expressions remain fail-closed because removing the generated _set wrapper is not yet proven scope- and ordering-equivalent for those expressions. Provider-specific nested-WITH support is declared separately by select.cte_derived, select.cte_set_branch, select.cte_scalar_root, and select.cte_definition_local.
- `select.cte_set` (Translated) Root CTEs and set operations are represented structurally.
- `select.cte_set_branch` (Rejected) Nested CTE form remains fail-closed.
- `select.distinct_on` (Rejected) PostgreSQL first-row-per-group DISTINCT ON semantics have no proven cross-provider lowering and remain fail-closed.
- `select.fetch_percent` (Rejected) SQL capability 'select.fetch_percent' has no proven native or semantics-preserving lowering for MsSqlServer.
- `select.fetch_with_ties` (Rejected) SQL capability 'select.fetch_with_ties' has no proven native or semantics-preserving lowering for MsSqlServer.
- `select.lateral_derived` (Rejected) SQL capability 'select.lateral_derived' has no proven native support for MsSqlServer.
- `select.pivot` (Supported) Native, single-measure table rotation with a fixed IN list.
- `select.recursive_cte` (Rejected) SQL capability 'select.recursive_cte' remains fail-closed for MsSqlServer because its recursive CTE syntax is not the modeled WITH RECURSIVE contract.
- `select.row_limit` (Translated) Structured Core row-count limits are translated to provider-native target syntax. Raw LIMIT spelling is accepted only for PostgreSQL, MySQL, and SQLite source dialects. PostgreSQL LIMIT ALL is canonicalized to no row-count limit, including LIMIT ALL OFFSET n where only the offset remains; MySQL and SQLite reject LIMIT ALL. MySQL and SQLite additionally accept native LIMIT offset,row_count and canonicalize the first integer to OFFSET and the second to LIMIT; PostgreSQL comma-form LIMIT is rejected. Raw bare OFFSET remains valid PostgreSQL syntax; MySQL and SQLite accept OFFSET only after LIMIT, and comma-form LIMIT cannot be combined with a separate OFFSET clause. PostgreSQL, Oracle, and Firebird raw source may use the modeled SQL-standard integer OFFSET ... ROW(S) and FETCH FIRST/NEXT ... ROW(S) ONLY forms, including FETCH without OFFSET; PostgreSQL may omit ROW/ROWS after OFFSET and may omit the FETCH count, which canonicalizes to one row. Explicit LIMIT and FETCH clauses remain mutually exclusive at the raw source boundary, including LIMIT ALL, matching PostgreSQL's alternative-syntax grammar. SQL Server raw OFFSET/FETCH requires statement-level ORDER BY, FETCH requires a preceding OFFSET, and TOP cannot share the same query scope. Oracle FETCH ... PERCENT is modeled separately by select.fetch_percent as a typed native percentage; percentage expressions beyond numeric literals and non-integer row-count expressions remain fail-closed. FETCH ... WITH TIES is modeled separately by select.fetch_with_ties because its result cardinality can exceed the FETCH count.
- `select.singleton` (Translated) SELECT without FROM preserves singleton-row semantics.
- `select.tablesample` (Supported) Native base-table sampling with a literal size. Oracle uses SAMPLE. MySQL requires HeatWave.
- `select.unpivot` (Supported) Native, single-measure table rotation with a fixed IN list.
- `set.except_all` (Rejected) Duplicate-preserving EXCEPT ALL remains fail-closed for this target provider until a provider/version-specific semantic contract is declared.
- `set.intersect_all` (Rejected) Duplicate-preserving INTERSECT ALL remains fail-closed for this target provider until a provider/version-specific semantic contract is declared.
- `temporal.current_keywords` (Supported) CURRENT_DATE/TIME/TIMESTAMP use provider translation where required.
- `temporal.date_arithmetic` (Translated) Date-add units DAY, WEEK, MONTH, QUARTER, YEAR, HOUR, MINUTE, and SECOND are typed in the closed F# AST. PostgreSQL, MySQL, SQL Server, and Firebird have declared lowering for all eight units. Oracle and SQLite currently admit DAY, WEEK, HOUR, MINUTE, and SECOND only; MONTH, QUARTER, and YEAR remain fail-closed because Oracle YEAR-TO-MONTH interval arithmetic can reject invalid rollover dates while SQLite defaults to ceiling rollover and its semantics-preserving floor modifier requires a separately proven SQLite 3.46+ target profile. Raw source grammar includes SQL Server/Firebird DATEADD, MySQL TIMESTAMPADD, SQL Server DATEPART, PostgreSQL DATE_PART, and the existing DATEDIFF families. Cross-provider non-DAY date difference remains fail-closed because provider boundary-counting semantics are not proven equivalent.
- `temporal.date_format` (Translated) Date formatting uses declared provider lowering.
- `temporal.date_only` (Rejected) MySQL DATE(expr) cross-dialect lowering remains fail-closed because untyped string coercion semantics are not proven equivalent.
- `temporal.date_part.clock` (Supported) HOUR, MINUTE, and SECOND are represented canonically. PostgreSQL, MySQL, SQL Server, SQLite, and Firebird have declared target lowering; Firebird uses native EXTRACT with a TIME cast to preserve clock values up to native fractional-second precision. Oracle remains target-gated until operand temporal-type semantics are proven.
- `temporal.date_part.day_of_year` (Supported) PostgreSQL DOY is one-based (1..366); Firebird YEARDAY is zero-based (0..365). Firebird/PostgreSQL cross-targets use bounded SMALLINT +1/-1, while MySQL DAYOFYEAR, SQLite integer-cast STRFTIME('%j') and SQL Server DATEPART(DAYOFYEAR, CAST(value AS DATE)) preserve the source meaning (subtracting one for YEARDAY). Oracle uses TO_NUMBER(TO_CHAR(CAST(value AS DATE), 'DDD', 'NLS_CALENDAR=Gregorian')), subtracting one for YEARDAY. The date operand is emitted once; source grammar remains unchanged.
- `temporal.date_part.iso_week` (Supported) PostgreSQL and Firebird EXTRACT(WEEK), PostgreSQL DATE_PART('week', value), and SQL Server DATEPART(ISO_WEEK/ISOWK/ISOWW, value) use ISO-8601 Monday-first weeks 1..53. MySQL target emits WEEK(date,3), never session-default WEEK; SQLite derives the ordinal week number from the ISO week's Thursday via integer CAST and division, without SQLite 3.46+ %V. SQL Server target uses DATEPART(ISO_WEEK, CAST(value AS DATE)), independent of DATEFIRST for date-valued operands. Oracle target uses TO_NUMBER(TO_CHAR(CAST(value AS DATE), 'IW')) for date-valued operands. Session-dependent SQL Server DATEPART(WEEK/WK/WW), unproven WEEK source functions and other source EXTRACT(WEEK) spellings remain rejected.
- `temporal.date_part.iso_weekday` (Supported) PostgreSQL ISODOW counts Monday=1 through Sunday=7. MySQL WEEKDAY is Monday=0 and lowers with +1; SQLite STRFTIME('%w') is Sunday=0 and lowers with integer modulo +1; Firebird WEEKDAY is Sunday=0 and lowers with MOD(WEEKDAY+6,7)+1 as SMALLINT. SQL Server derives Monday-one numbering from DATEDIFF against 1900-01-01 using normalized modulo, independent of DATEFIRST. Oracle derives Monday-one numbering from Gregorian TRUNC and normalized MOD against DATE '1900-01-01'. Non-PostgreSQL ISODOW source syntax remains rejected.
- `temporal.date_part.iso_year` (Rejected) PostgreSQL ISOYEAR is the ISO-8601 week-year, which can differ from calendar YEAR near New Year. MySQL uses YEARWEEK(date,3) DIV 100; SQLite derives the year from the week's Thursday with DATE(...,'-3 days','weekday 4') and casts STRFTIME('%Y') to integer without requiring SQLite 3.46. SQL Server 16.0+ with an explicit target profile derives the Thursday via DATEADD(day,3,DATETRUNC(iso_week,CAST(value AS DATE))); date-valued operands preserve ISO year independently of DATEFIRST. Firebird 5.0+ with an explicit target profile derives the Thursday via nonnegative day offsets from Monday 0001-01-01, integer division by seven, and DATEADD. Oracle uses EXTRACT(YEAR FROM (TRUNC(CAST(value AS DATE),'IW') + 3)) for date-valued operands independent of NLS_CALENDAR. These lowerings emit the date operand once. Missing or older SQL Server and Firebird profiles and non-PostgreSQL ISOYEAR source syntax remain rejected.
- `temporal.date_part.postgres_extended` (Rejected) PostgreSQL-native EXTRACT includes DOW, DOY, ISODOW, ISOYEAR, WEEK, EPOCH, CENTURY, DECADE, MILLENNIUM, JULIAN, MILLISECONDS, MICROSECONDS, TIMEZONE, TIMEZONE_HOUR, and TIMEZONE_MINUTE. Firebird has separately proven WEEK, DOW, ISODOW, DOY and versioned ISOYEAR mappings; MySQL/SQLite have separate WEEK, ISODOW and ISOYEAR target mappings; this aggregate stays rejected outside PostgreSQL because other extended fields have no proven lowering.
- `temporal.date_part.quarter` (Supported) QUARTER is represented canonically. PostgreSQL emits native EXTRACT; MySQL and SQL Server use native quarter/datepart semantics; SQLite derives it from the numeric month; Firebird derives it from EXTRACT(MONTH) with integer arithmetic and a SMALLINT cast (no Firebird 5 dependency). Oracle uses CEIL(EXTRACT(MONTH FROM CAST(value AS DATE)) / 3) for date-valued operands, independent of NLS_CALENDAR; Oracle source EXTRACT(QUARTER) remains rejected.
- `temporal.date_part.sunday_zero_weekday` (Supported) PostgreSQL DOW and Firebird native WEEKDAY number Sunday=0 through Saturday=6. MySQL DAYOFWEEK is Sunday=1 and lowers with -1; SQLite STRFTIME('%w') is Sunday=0 but needs an INTEGER cast. SQL Server derives Sunday-zero numbering from DATEDIFF against 1900-01-07 using normalized modulo. Oracle derives Sunday-zero numbering from Gregorian TRUNC and normalized MOD against DATE '1900-01-07'. MySQL/Oracle source EXTRACT(DOW ...) remains invalid.
- `temporal.formatted_parse` (Rejected) Formatted parse uses declared provider lowering.
- `temporal.offset_timestamp` (Translated) Offset timestamps use the provider declared representation.
- `temporal.standalone_time` (Translated) Standalone TIME follows provider type capability.
- `temporal.typed_literals` (Translated) Structured Core DATE, TIME, and TIMESTAMP values are represented as typed temporal values and bound as provider parameters. Raw typed-literal spelling is source-profiled before AST canonicalization: PostgreSQL accepts DATE, TIME, TIMESTAMP, TIMESTAMP WITH TIME ZONE, and TIMESTAMP WITHOUT TIME ZONE; TIME WITH TIME ZONE remains fail-closed because the Core scalar model has no offset-time representation. MySQL accepts the basic forms (DATE/TIME/TIMESTAMP) but not WITH/WITHOUT TIME ZONE qualifiers; SQLite rejects ANSI typed-literal spelling; Oracle accepts DATE and TIMESTAMP basic spelling but not standalone TIME or the Core TIMESTAMP WITH/WITHOUT TIME ZONE spelling; Firebird accepts basic DATE/TIME/TIMESTAMP spelling, with zone information carried inside the literal value rather than a WITH/WITHOUT TIME ZONE type qualifier; SQL Server rejects ANSI typed-literal spelling and uses string values with CAST/CONVERT instead.
- `transaction.savepoint` (Supported) Static savepoint analysis with provider-specific transaction boundaries. SQL Server uses SAVE TRANSACTION.
- `window.basic` (Translated) OVER with PARTITION BY and ORDER BY is represented structurally.
- `window.exclude` (Rejected) SQL capability 'window.exclude' has no proven frame-exclusion semantics for this provider.
- `window.frame` (Translated) ROWS/RANGE frames are represented structurally.
- `window.groups` (Rejected) SQL capability 'window.groups' has no proven native peer-frame semantics for this provider.
- `window.null_treatment` (Rejected) SQL capability 'window.null_treatment' requires an explicit target profile for MsSqlServer ServerVersion 16.0+.
- `window.null_treatment.first_last` (Rejected) SQL capability 'window.null_treatment' requires an explicit target profile for MsSqlServer ServerVersion 16.0+.
- `window.null_treatment.ignore` (Rejected) SQL capability 'window.null_treatment' requires an explicit target profile for MsSqlServer ServerVersion 16.0+.
- `window.range_offset` (Rejected) Core permits numeric RANGE offsets except on SQL Server. Frame and ordering validation still apply.

## MySQL

- `aggregate.filtered_count` (Translated) COUNT(*) and COUNT(direct local column) FILTER from an admissible source lower to MySQL COUNT(CASE WHEN predicate THEN value END) or SQL Server 64-bit COUNT_BIG(CASE WHEN predicate THEN value END). DISTINCT direct-column COUNT is separately proven by aggregate.filtered_distinct_count; SUM, computed operands and unbounded predicates remain fail-closed.
- `aggregate.filtered_distinct_count` (Translated) COUNT(DISTINCT direct local column) FILTER with bounded local predicates lowers to COUNT(DISTINCT CASE WHEN ... THEN column END) on MySQL and 64-bit COUNT_BIG(DISTINCT CASE WHEN ... THEN column END) on SQL Server. DISTINCT window aggregates, computed/volatile expressions, multiple DISTINCT operands, unbounded predicates and raw MySQL/SQL Server FILTER source grammar remain rejected.
- `aggregate.string` (Translated) String aggregation lowers to provider-native syntax.
- `aggregate.string.dynamic_separator` (Rejected) Dynamic aggregate separators remain fail-closed.
- `aggregate.string.ordering` (Supported) MySQL GROUP_CONCAT supports inline ORDER BY and SEPARATOR.
- `ddl.truncate_table` (Supported) Destructive same-provider TRUNCATE TABLE requires one qualified table and independent live validation.
- `dml.advanced` (Rejected) Portable column-only DML RETURNING is tracked separately by dml.returning_output, deterministic explicit-target INSERT conflict handling by dml.upsert_merge, and metadata-assured single-row SQL Server MERGE by dml.merge.single_row. general MERGE with multi-row/table/query sources, Oracle MERGE, cross-provider MERGE lowering, MySQL any-unique-key ON DUPLICATE KEY lowering without a sole-enforced-key equivalence proof, and conflict-update predicates/functions/subqueries remain outside the proven contract.
- `dml.basic` (Translated) INSERT VALUES, UPDATE, and DELETE use the structured DML path.
- `dml.conflict_do_nothing_any` (Rejected) Targetless ON CONFLICT DO NOTHING is available only for native PostgreSQL and version-proven SQLite; other providers remain fail-closed.
- `dml.delete.using` (Rejected) Joined DELETE remains fail-closed for this target provider until an equivalent target-row contract is proven.
- `dml.insert_implicit_columns` (Supported) INSERT INTO table VALUES (...) and INSERT INTO table SELECT ... without an explicit target-column list are preserved only for same-provider native compilation. Core validates uniform implicit VALUES row width but does not guess target-table column order or source/target width for implicit INSERT ... SELECT, leaving the native provider to validate its own schema contract. Cross-provider translation and conflict handling without explicit target columns remain fail-closed.
- `dml.insert_select` (Translated) INSERT SELECT is supported for statically-known source width.
- `dml.insert_select.cte_scope` (Translated) Statement-root CTE INSERT SELECT placement is provider-aware.
- `dml.merge.single_row` (Rejected) Canonical MERGE lowering is currently proven only for native SQL Server single-row USING (VALUES ...) statements; this provider remains fail-closed.
- `dml.nested_cte_scope` (Translated) Nested DML CTEs use scope-preserving direct lowering, including output ordinal ordering.
- `dml.returning.expression` (Rejected) Rich RETURNING expressions remain fail-closed for this target provider.
- `dml.returning_output` (Rejected) MySQL has no declared INSERT/UPDATE/DELETE RETURNING result-row equivalent in the Core MySQL 8.4 target profile.
- `dml.target_alias` (Rejected) DML target aliases remain target-gated until an equivalent provider-specific mutation alias contract is declared.
- `dml.update.boolean_assignment` (Translated) Boolean UPDATE assignment follows scalar-boolean capability.
- `dml.update.from` (Rejected) UPDATE ... FROM remains fail-closed for this target provider.
- `dml.update_expression` (Translated) UPDATE SET accepts structured scalar expressions.
- `dml.upsert_merge` (Rejected) MySQL ON DUPLICATE KEY UPDATE can fire on any UNIQUE or PRIMARY KEY and has no explicit conflict target. Core inventories provider-native enforced unique keys, including richer partial/expression/prefix shapes. The compiler has a conditional single-row DO UPDATE path only when an explicit ServerVersion 8.0.19+ target profile and statement-level assurance prove the matched explicit conflict target is the sole enforced native conflict source; it uses a proposed-row alias rather than deprecated VALUES(column). Because this capability matrix has no per-statement assurance input, the default capability remains Rejected and fail-closed; DO NOTHING, multiple native conflict sources, richer unsupported enforced unique sources, and typed approval execution remain rejected.
- `expression.arithmetic` (Translated) Arithmetic operators are preserved structurally.
- `expression.boolean_literal_source` (Translated) Structured Core boolean values remain canonical. Raw SQL Server source rejects bare TRUE/FALSE before AST canonicalization because T-SQL bit constants use 0/1 and Core does not reinterpret those bare tokens as identifiers; quoted identifiers and numeric bit predicates remain available.
- `expression.boolean_select` (Supported) Boolean projection follows provider scalar-boolean capability.
- `expression.cast` (Translated) Standard CAST input is parsed into the closed algebraic SqlType model before normalization. Source spelling is retained for same-provider rendering. Cross-provider lowering uses typed semantics. Provider-native types carry explicit source-provider identity and fail closed at TargetCapability when no equivalent target type is proven. Raw PostgreSQL :: cast spelling remains source-dialect gated and is accepted only when the declared source dialect is PostgreSQL.
- `expression.concat` (Translated) Canonical string concatenation is translated to CONCAT(left, right). Raw MySQL source || is accepted as concatenation only when the separate source capability profile declares PIPES_AS_CONCAT or ANSI sql_mode; without that source-session contract it remains fail-closed because MySQL otherwise interprets || as logical OR. A target profile alone never authorizes the source spelling.
- `expression.filter` (Rejected) Aggregate FILTER has no declared portable target contract for MySQL.
- `expression.interval` (Rejected) PostgreSQL-style INTERVAL 'literal' has no declared target equivalent for this provider. Raw SQL that parses into this Core interval-literal shape is also rejected when the declared source dialect is non-PostgreSQL; provider-native interval forms such as MySQL INTERVAL expr unit require a separate structured translation contract.
- `expression.like_escape` (Translated) Explicit single-character literal LIKE ESCAPE is represented structurally and emitted for all target providers while the pattern remains parameterized. Dynamic, empty, multi-character, and control-character escape specifications fail-closed. MySQL NO_BACKSLASH_ESCAPES source requires the explicit escape contract for raw LIKE; target rendering does not rely on provider-default escape semantics.
- `expression.modulo` (Supported) Native modulo operator is supported.
- `expression.unary_numeric` (Translated) Unary numeric +expr and -expr are represented structurally for non-literal operands across all providers; signed numeric literals preserve their existing literal representation. Unary plus is normalized as an identity operation and unary minus is emitted natively.
- `function.abbrev` (Rejected) SQL capability 'function.abbrev' is unavailable for MySQL.
- `function.abs` (Supported) Core models ABS as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.acos` (Supported) Core models ACOS as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.acosd` (Rejected) SQL capability 'function.acosd' is unavailable for MySQL.
- `function.acosh` (Rejected) SQL capability 'function.acosh' is unavailable for MySQL.
- `function.add_months` (Rejected) SQL capability 'function.add_months' is unavailable for MySQL.
- `function.adddate` (Supported) Native-only ADDDATE accepts 2 argument(s). Types and semantics follow the server.
- `function.addtime` (Supported) Native-only ADDTIME accepts 2 argument(s). Types and semantics follow the server.
- `function.aes_decrypt` (Supported) Native-only AES_DECRYPT accepts 2 to 6 argument(s). Types and semantics follow the server.
- `function.aes_encrypt` (Supported) Native-only AES_ENCRYPT accepts 2 to 6 argument(s). Types and semantics follow the server.
- `function.age` (Rejected) SQL capability 'function.age' is unavailable for MySQL.
- `function.any_value` (Supported) MySQL ANY_VALUE accepts one scalar expression and is not an aggregate.
- `function.approx_count_distinct` (Rejected) SQL capability 'function.approx_count_distinct' is unavailable for MySQL.
- `function.approx_median` (Rejected) SQL capability 'function.approx_median' is unavailable for MySQL.
- `function.area` (Rejected) SQL capability 'function.area' is unavailable for MySQL.
- `function.array_agg` (Rejected) SQL capability 'function.array_agg' is unavailable for MySQL.
- `function.array_append` (Rejected) SQL capability 'function.array_append' is unavailable for MySQL.
- `function.array_cat` (Rejected) SQL capability 'function.array_cat' is unavailable for MySQL.
- `function.array_dims` (Rejected) SQL capability 'function.array_dims' is unavailable for MySQL.
- `function.array_fill` (Rejected) SQL capability 'function.array_fill' is unavailable for MySQL.
- `function.array_larger` (Rejected) SQL capability 'function.array_larger' is unavailable for MySQL.
- `function.array_length` (Rejected) SQL capability 'function.array_length' is unavailable for MySQL.
- `function.array_lower` (Rejected) SQL capability 'function.array_lower' is unavailable for MySQL.
- `function.array_ndims` (Rejected) SQL capability 'function.array_ndims' is unavailable for MySQL.
- `function.array_position` (Rejected) SQL capability 'function.array_position' is unavailable for MySQL.
- `function.array_positions` (Rejected) SQL capability 'function.array_positions' is unavailable for MySQL.
- `function.array_prepend` (Rejected) SQL capability 'function.array_prepend' is unavailable for MySQL.
- `function.array_remove` (Rejected) SQL capability 'function.array_remove' is unavailable for MySQL.
- `function.array_replace` (Rejected) SQL capability 'function.array_replace' is unavailable for MySQL.
- `function.array_sample` (Rejected) SQL capability 'function.array_sample' is unavailable for MySQL.
- `function.array_shuffle` (Rejected) SQL capability 'function.array_shuffle' is unavailable for MySQL.
- `function.array_smaller` (Rejected) SQL capability 'function.array_smaller' is unavailable for MySQL.
- `function.array_to_json` (Rejected) SQL capability 'function.array_to_json' is unavailable for MySQL.
- `function.array_to_string` (Rejected) SQL capability 'function.array_to_string' is unavailable for MySQL.
- `function.array_to_tsvector` (Rejected) SQL capability 'function.array_to_tsvector' is unavailable for MySQL.
- `function.array_upper` (Rejected) SQL capability 'function.array_upper' is unavailable for MySQL.
- `function.ascii` (Supported) Native-only ASCII accepts 1 argument(s). Types and semantics follow the server.
- `function.ascii_char` (Rejected) SQL capability 'function.ascii_char' is unavailable for MySQL.
- `function.ascii_val` (Rejected) SQL capability 'function.ascii_val' is unavailable for MySQL.
- `function.asciistr` (Rejected) SQL capability 'function.asciistr' is unavailable for MySQL.
- `function.asin` (Supported) Core models ASIN as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.asind` (Rejected) SQL capability 'function.asind' is unavailable for MySQL.
- `function.asinh` (Rejected) SQL capability 'function.asinh' is unavailable for MySQL.
- `function.atan` (Supported) Core models ATAN as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.atan2` (Supported) Native-only ATAN2 accepts 2 argument(s). Types and semantics follow the server.
- `function.atan2d` (Rejected) SQL capability 'function.atan2d' is unavailable for MySQL.
- `function.atand` (Rejected) SQL capability 'function.atand' is unavailable for MySQL.
- `function.atanh` (Rejected) SQL capability 'function.atanh' is unavailable for MySQL.
- `function.atn2` (Rejected) SQL capability 'function.atn2' is unavailable for MySQL.
- `function.avg` (Supported) Core models AVG as a Aggregate function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.base64_decode` (Rejected) SQL capability 'function.base64_decode' is unavailable for MySQL.
- `function.base64_encode` (Rejected) SQL capability 'function.base64_encode' is unavailable for MySQL.
- `function.bin` (Supported) Native-only BIN accepts 1 argument(s). Types and semantics follow the server.
- `function.bin_and` (Rejected) SQL capability 'function.bin_and' is unavailable for MySQL.
- `function.bin_not` (Rejected) SQL capability 'function.bin_not' is unavailable for MySQL.
- `function.bin_or` (Rejected) SQL capability 'function.bin_or' is unavailable for MySQL.
- `function.bin_shl` (Rejected) SQL capability 'function.bin_shl' is unavailable for MySQL.
- `function.bin_shl_rot` (Rejected) SQL capability 'function.bin_shl_rot' is unavailable for MySQL.
- `function.bin_shr` (Rejected) SQL capability 'function.bin_shr' is unavailable for MySQL.
- `function.bin_shr_rot` (Rejected) SQL capability 'function.bin_shr_rot' is unavailable for MySQL.
- `function.bin_to_num` (Rejected) SQL capability 'function.bin_to_num' is unavailable for MySQL.
- `function.bin_to_uuid` (Supported) Native-only BIN_TO_UUID accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.bin_xor` (Rejected) SQL capability 'function.bin_xor' is unavailable for MySQL.
- `function.bit` (Rejected) SQL capability 'function.bit' is unavailable for MySQL.
- `function.bit_and` (Supported) Native-only BIT_AND accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.bit_and_agg` (Rejected) SQL capability 'function.bit_and_agg' is unavailable for MySQL.
- `function.bit_count` (Supported) Native-only BIT_COUNT accepts 1 argument(s). Types and semantics follow the server.
- `function.bit_length` (Supported) Native-only BIT_LENGTH accepts 1 argument(s). Types and semantics follow the server.
- `function.bit_or` (Supported) Native-only BIT_OR accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.bit_or_agg` (Rejected) SQL capability 'function.bit_or_agg' is unavailable for MySQL.
- `function.bit_xor` (Supported) Native-only BIT_XOR accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.bit_xor_agg` (Rejected) SQL capability 'function.bit_xor_agg' is unavailable for MySQL.
- `function.bitand` (Rejected) SQL capability 'function.bitand' is unavailable for MySQL.
- `function.bitmap_bit_position` (Rejected) SQL capability 'function.bitmap_bit_position' is unavailable for MySQL.
- `function.bitmap_bucket_number` (Rejected) SQL capability 'function.bitmap_bucket_number' is unavailable for MySQL.
- `function.bitor` (Rejected) SQL capability 'function.bitor' is unavailable for MySQL.
- `function.bitxor` (Rejected) SQL capability 'function.bitxor' is unavailable for MySQL.
- `function.blob_append` (Rejected) SQL capability 'function.blob_append' is unavailable for MySQL.
- `function.bool` (Rejected) SQL capability 'function.bool' is unavailable for MySQL.
- `function.bool_and` (Rejected) SQL capability 'function.bool_and' is unavailable for MySQL.
- `function.bool_or` (Rejected) SQL capability 'function.bool_or' is unavailable for MySQL.
- `function.bound_box` (Rejected) SQL capability 'function.bound_box' is unavailable for MySQL.
- `function.box` (Rejected) SQL capability 'function.box' is unavailable for MySQL.
- `function.bpchar_larger` (Rejected) SQL capability 'function.bpchar_larger' is unavailable for MySQL.
- `function.bpchar_smaller` (Rejected) SQL capability 'function.bpchar_smaller' is unavailable for MySQL.
- `function.broadcast` (Rejected) SQL capability 'function.broadcast' is unavailable for MySQL.
- `function.btrim` (Rejected) SQL capability 'function.btrim' is unavailable for MySQL.
- `function.cardinality` (Rejected) SQL capability 'function.cardinality' is unavailable for MySQL.
- `function.cashlarger` (Rejected) SQL capability 'function.cashlarger' is unavailable for MySQL.
- `function.cashsmaller` (Rejected) SQL capability 'function.cashsmaller' is unavailable for MySQL.
- `function.cbrt` (Rejected) SQL capability 'function.cbrt' is unavailable for MySQL.
- `function.center` (Rejected) SQL capability 'function.center' is unavailable for MySQL.
- `function.changes` (Rejected) SQL capability 'function.changes' is unavailable for MySQL.
- `function.char` (Rejected) SQL capability 'function.char' is unavailable for MySQL.
- `function.char_to_uuid` (Rejected) SQL capability 'function.char_to_uuid' is unavailable for MySQL.
- `function.chartorowid` (Rejected) SQL capability 'function.chartorowid' is unavailable for MySQL.
- `function.chr` (Rejected) SQL capability 'function.chr' is unavailable for MySQL.
- `function.cidr` (Rejected) SQL capability 'function.cidr' is unavailable for MySQL.
- `function.circle` (Rejected) SQL capability 'function.circle' is unavailable for MySQL.
- `function.clock_timestamp` (Rejected) SQL capability 'function.clock_timestamp' is unavailable for MySQL.
- `function.coalesce` (Supported) Core models COALESCE with at least two arguments. Type coercion follows the target.
- `function.coercibility` (Supported) Native-only COERCIBILITY accepts 1 argument(s). Types and semantics follow the server.
- `function.col_description` (Rejected) SQL capability 'function.col_description' is unavailable for MySQL.
- `function.collation` (Rejected) SQL capability 'function.collation' is unavailable for MySQL.
- `function.compare_decfloat` (Rejected) SQL capability 'function.compare_decfloat' is unavailable for MySQL.
- `function.compose` (Rejected) SQL capability 'function.compose' is unavailable for MySQL.
- `function.compress` (Supported) Native-only COMPRESS accepts 1 argument(s). Types and semantics follow the server.
- `function.con_dbid_to_id` (Rejected) SQL capability 'function.con_dbid_to_id' is unavailable for MySQL.
- `function.con_guid_to_id` (Rejected) SQL capability 'function.con_guid_to_id' is unavailable for MySQL.
- `function.con_id_to_con_name` (Rejected) SQL capability 'function.con_id_to_con_name' is unavailable for MySQL.
- `function.con_id_to_dbid` (Rejected) SQL capability 'function.con_id_to_dbid' is unavailable for MySQL.
- `function.con_id_to_guid` (Rejected) SQL capability 'function.con_id_to_guid' is unavailable for MySQL.
- `function.con_id_to_uid` (Rejected) SQL capability 'function.con_id_to_uid' is unavailable for MySQL.
- `function.con_name_to_id` (Rejected) SQL capability 'function.con_name_to_id' is unavailable for MySQL.
- `function.con_uid_to_id` (Rejected) SQL capability 'function.con_uid_to_id' is unavailable for MySQL.
- `function.concat` (Supported) Native-only CONCAT accepts at least 1 argument(s). Types and semantics follow the server.
- `function.concat_ws` (Supported) Native-only CONCAT_WS accepts at least 2 argument(s). Types and semantics follow the server.
- `function.connection_id` (Supported) Native-only CONNECTION_ID accepts 0 argument(s). Types and semantics follow the server.
- `function.conv` (Supported) Native-only CONV accepts 3 argument(s). Types and semantics follow the server.
- `function.convert` (Rejected) SQL capability 'function.convert' is unavailable for MySQL.
- `function.convert_from` (Rejected) SQL capability 'function.convert_from' is unavailable for MySQL.
- `function.convert_to` (Rejected) SQL capability 'function.convert_to' is unavailable for MySQL.
- `function.convert_tz` (Supported) Native-only CONVERT_TZ accepts 3 argument(s). Types and semantics follow the server.
- `function.corr` (Rejected) SQL capability 'function.corr' is unavailable for MySQL.
- `function.cos` (Supported) Core models COS as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.cosd` (Rejected) SQL capability 'function.cosd' is unavailable for MySQL.
- `function.cosh` (Rejected) SQL capability 'function.cosh' is unavailable for MySQL.
- `function.cosine_distance` (Rejected) SQL capability 'function.cosine_distance' is unavailable for MySQL.
- `function.cot` (Supported) Native-only COT accepts 1 argument(s). Types and semantics follow the server.
- `function.cotd` (Rejected) SQL capability 'function.cotd' is unavailable for MySQL.
- `function.count` (Supported) Core models COUNT as a Aggregate function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.covar_pop` (Rejected) SQL capability 'function.covar_pop' is unavailable for MySQL.
- `function.covar_samp` (Rejected) SQL capability 'function.covar_samp' is unavailable for MySQL.
- `function.crc32` (Supported) Native-only CRC32 accepts 1 argument(s). Types and semantics follow the server.
- `function.crypt_hash` (Rejected) SQL capability 'function.crypt_hash' is unavailable for MySQL.
- `function.cume_dist` (Supported) Core models CUME_DIST as a Window function with 0 to 0 arguments. Argument, window and provider restrictions still apply.
- `function.curdate` (Supported) Native-only CURDATE accepts 0 argument(s). Types and semantics follow the server.
- `function.current_database` (Rejected) SQL capability 'function.current_database' is unavailable for MySQL.
- `function.current_role` (Rejected) SQL capability 'function.current_role' requires MySQL 8.0.0+.
- `function.current_schema` (Rejected) SQL capability 'function.current_schema' is unavailable for MySQL.
- `function.current_schemas` (Rejected) SQL capability 'function.current_schemas' is unavailable for MySQL.
- `function.curtime` (Supported) Native-only CURTIME accepts 0 argument(s). Types and semantics follow the server.
- `function.datalength` (Rejected) SQL capability 'function.datalength' is unavailable for MySQL.
- `function.date_add` (Supported) MySQL DATE_ADD(value, INTERVAL amount unit) preserves native interval semantics.
- `function.date_bin` (Rejected) SQL capability 'function.date_bin' is unavailable for MySQL.
- `function.date_larger` (Rejected) SQL capability 'function.date_larger' is unavailable for MySQL.
- `function.date_smaller` (Rejected) SQL capability 'function.date_smaller' is unavailable for MySQL.
- `function.date_sub` (Supported) MySQL DATE_SUB(value, INTERVAL amount unit) preserves native interval semantics.
- `function.date_subtract` (Rejected) SQL capability 'function.date_subtract' is unavailable for MySQL.
- `function.date_trunc` (Rejected) SQL capability 'function.date_trunc' is unavailable for MySQL.
- `function.datemultirange` (Rejected) SQL capability 'function.datemultirange' is unavailable for MySQL.
- `function.daterange` (Rejected) SQL capability 'function.daterange' is unavailable for MySQL.
- `function.daterange_canonical` (Rejected) SQL capability 'function.daterange_canonical' is unavailable for MySQL.
- `function.daterange_subdiff` (Rejected) SQL capability 'function.daterange_subdiff' is unavailable for MySQL.
- `function.datetime` (Rejected) SQL capability 'function.datetime' is unavailable for MySQL.
- `function.dayname` (Supported) Native-only DAYNAME accepts 1 argument(s). Types and semantics follow the server.
- `function.dayofmonth` (Supported) Native-only DAYOFMONTH accepts 1 argument(s). Types and semantics follow the server.
- `function.dayofweek` (Supported) Native-only DAYOFWEEK accepts 1 argument(s). Types and semantics follow the server.
- `function.dayofyear` (Supported) Native-only DAYOFYEAR accepts 1 argument(s). Types and semantics follow the server.
- `function.decode` (Rejected) SQL capability 'function.decode' is unavailable for MySQL.
- `function.decompose` (Rejected) SQL capability 'function.decompose' is unavailable for MySQL.
- `function.degrees` (Supported) Native-only DEGREES accepts 1 argument(s). Types and semantics follow the server.
- `function.dense_rank` (Supported) Core models DENSE_RANK as a Window function with 0 to 0 arguments. Argument, window and provider restrictions still apply.
- `function.dexp` (Rejected) SQL capability 'function.dexp' is unavailable for MySQL.
- `function.diagonal` (Rejected) SQL capability 'function.diagonal' is unavailable for MySQL.
- `function.diameter` (Rejected) SQL capability 'function.diameter' is unavailable for MySQL.
- `function.difference` (Rejected) SQL capability 'function.difference' is unavailable for MySQL.
- `function.div` (Rejected) SQL capability 'function.div' is unavailable for MySQL.
- `function.dlog1` (Rejected) SQL capability 'function.dlog1' is unavailable for MySQL.
- `function.dlog10` (Rejected) SQL capability 'function.dlog10' is unavailable for MySQL.
- `function.dround` (Rejected) SQL capability 'function.dround' is unavailable for MySQL.
- `function.dtrunc` (Rejected) SQL capability 'function.dtrunc' is unavailable for MySQL.
- `function.dump` (Rejected) SQL capability 'function.dump' is unavailable for MySQL.
- `function.elt` (Supported) Native-only ELT accepts at least 2 argument(s). Types and semantics follow the server.
- `function.empty_blob` (Rejected) SQL capability 'function.empty_blob' is unavailable for MySQL.
- `function.empty_clob` (Rejected) SQL capability 'function.empty_clob' is unavailable for MySQL.
- `function.encode` (Rejected) SQL capability 'function.encode' is unavailable for MySQL.
- `function.erf` (Rejected) SQL capability 'function.erf' is unavailable for MySQL.
- `function.erfc` (Rejected) SQL capability 'function.erfc' is unavailable for MySQL.
- `function.every` (Rejected) SQL capability 'function.every' is unavailable for MySQL.
- `function.exp` (Supported) Core models EXP as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.export_set` (Supported) Native-only EXPORT_SET accepts 3 to 5 argument(s). Types and semantics follow the server.
- `function.extractvalue` (Supported) Native-only EXTRACTVALUE accepts 2 argument(s). Types and semantics follow the server.
- `function.factorial` (Rejected) SQL capability 'function.factorial' is unavailable for MySQL.
- `function.family` (Rejected) SQL capability 'function.family' is unavailable for MySQL.
- `function.field` (Supported) Native-only FIELD accepts at least 2 argument(s). Types and semantics follow the server.
- `function.find_in_set` (Supported) Native-only FIND_IN_SET accepts 2 argument(s). Types and semantics follow the server.
- `function.first_day` (Rejected) SQL capability 'function.first_day' is unavailable for MySQL.
- `function.first_value` (Supported) Core models FIRST_VALUE as a Window function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.float4` (Rejected) SQL capability 'function.float4' is unavailable for MySQL.
- `function.float4larger` (Rejected) SQL capability 'function.float4larger' is unavailable for MySQL.
- `function.float4smaller` (Rejected) SQL capability 'function.float4smaller' is unavailable for MySQL.
- `function.float8` (Rejected) SQL capability 'function.float8' is unavailable for MySQL.
- `function.float8larger` (Rejected) SQL capability 'function.float8larger' is unavailable for MySQL.
- `function.float8smaller` (Rejected) SQL capability 'function.float8smaller' is unavailable for MySQL.
- `function.floor` (Supported) Core models FLOOR as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.format_bytes` (Supported) Native-only FORMAT_BYTES accepts 1 argument(s). Types and semantics follow the server.
- `function.format_pico_time` (Supported) Native-only FORMAT_PICO_TIME accepts 1 argument(s). Types and semantics follow the server.
- `function.format_type` (Rejected) SQL capability 'function.format_type' is unavailable for MySQL.
- `function.found_rows` (Supported) Native-only FOUND_ROWS accepts 0 argument(s). Types and semantics follow the server.
- `function.from_base64` (Supported) Native-only FROM_BASE64 accepts 1 argument(s). Types and semantics follow the server.
- `function.from_days` (Supported) Native-only FROM_DAYS accepts 1 argument(s). Types and semantics follow the server.
- `function.from_tz` (Rejected) SQL capability 'function.from_tz' is unavailable for MySQL.
- `function.from_unixtime` (Supported) Native-only FROM_UNIXTIME accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.gcd` (Rejected) SQL capability 'function.gcd' is unavailable for MySQL.
- `function.gen_random_uuid` (Rejected) SQL capability 'function.gen_random_uuid' is unavailable for MySQL.
- `function.gen_uuid` (Rejected) SQL capability 'function.gen_uuid' is unavailable for MySQL.
- `function.get_bit` (Rejected) SQL capability 'function.get_bit' is unavailable for MySQL.
- `function.get_byte` (Rejected) SQL capability 'function.get_byte' is unavailable for MySQL.
- `function.get_current_ts_config` (Rejected) SQL capability 'function.get_current_ts_config' is unavailable for MySQL.
- `function.getdatabaseencoding` (Rejected) SQL capability 'function.getdatabaseencoding' is unavailable for MySQL.
- `function.glob` (Rejected) SQL capability 'function.glob' is unavailable for MySQL.
- `function.greatest` (Supported) Native-only GREATEST accepts at least 2 argument(s). Types and semantics follow the server.
- `function.group_id` (Rejected) SQL capability 'function.group_id' is unavailable for MySQL.
- `function.grouping` (Rejected) SQL capability 'function.grouping' is unavailable for MySQL.
- `function.grouping_id` (Rejected) SQL capability 'function.grouping_id' is unavailable for MySQL.
- `function.gtid_subset` (Supported) Native-only GTID_SUBSET accepts 2 argument(s). Types and semantics follow the server.
- `function.gtid_subtract` (Supported) Native-only GTID_SUBTRACT accepts 2 argument(s). Types and semantics follow the server.
- `function.has_any_column_privilege` (Rejected) SQL capability 'function.has_any_column_privilege' is unavailable for MySQL.
- `function.has_column_privilege` (Rejected) SQL capability 'function.has_column_privilege' is unavailable for MySQL.
- `function.has_database_privilege` (Rejected) SQL capability 'function.has_database_privilege' is unavailable for MySQL.
- `function.has_foreign_data_wrapper_privilege` (Rejected) SQL capability 'function.has_foreign_data_wrapper_privilege' is unavailable for MySQL.
- `function.has_function_privilege` (Rejected) SQL capability 'function.has_function_privilege' is unavailable for MySQL.
- `function.has_language_privilege` (Rejected) SQL capability 'function.has_language_privilege' is unavailable for MySQL.
- `function.has_parameter_privilege` (Rejected) SQL capability 'function.has_parameter_privilege' is unavailable for MySQL.
- `function.has_schema_privilege` (Rejected) SQL capability 'function.has_schema_privilege' is unavailable for MySQL.
- `function.has_sequence_privilege` (Rejected) SQL capability 'function.has_sequence_privilege' is unavailable for MySQL.
- `function.has_server_privilege` (Rejected) SQL capability 'function.has_server_privilege' is unavailable for MySQL.
- `function.has_table_privilege` (Rejected) SQL capability 'function.has_table_privilege' is unavailable for MySQL.
- `function.has_tablespace_privilege` (Rejected) SQL capability 'function.has_tablespace_privilege' is unavailable for MySQL.
- `function.has_type_privilege` (Rejected) SQL capability 'function.has_type_privilege' is unavailable for MySQL.
- `function.hash` (Rejected) SQL capability 'function.hash' is unavailable for MySQL.
- `function.height` (Rejected) SQL capability 'function.height' is unavailable for MySQL.
- `function.hex` (Supported) Native-only HEX accepts 1 argument(s). Types and semantics follow the server.
- `function.hex_decode` (Rejected) SQL capability 'function.hex_decode' is unavailable for MySQL.
- `function.hex_encode` (Rejected) SQL capability 'function.hex_encode' is unavailable for MySQL.
- `function.hextoraw` (Rejected) SQL capability 'function.hextoraw' is unavailable for MySQL.
- `function.host` (Rejected) SQL capability 'function.host' is unavailable for MySQL.
- `function.hostmask` (Rejected) SQL capability 'function.hostmask' is unavailable for MySQL.
- `function.icu_version` (Rejected) SQL capability 'function.icu_version' requires MySQL 8.0.4+.
- `function.if` (Rejected) SQL capability 'function.if' is unavailable for MySQL.
- `function.iif` (Rejected) SQL capability 'function.iif' is unavailable for MySQL.
- `function.inet6_aton` (Supported) Native-only INET6_ATON accepts 1 argument(s). Types and semantics follow the server.
- `function.inet6_ntoa` (Supported) Native-only INET6_NTOA accepts 1 argument(s). Types and semantics follow the server.
- `function.inet_aton` (Supported) Native-only INET_ATON accepts 1 argument(s). Types and semantics follow the server.
- `function.inet_merge` (Rejected) SQL capability 'function.inet_merge' is unavailable for MySQL.
- `function.inet_ntoa` (Supported) Native-only INET_NTOA accepts 1 argument(s). Types and semantics follow the server.
- `function.inet_same_family` (Rejected) SQL capability 'function.inet_same_family' is unavailable for MySQL.
- `function.initcap` (Rejected) SQL capability 'function.initcap' is unavailable for MySQL.
- `function.inner_product` (Rejected) SQL capability 'function.inner_product' is unavailable for MySQL.
- `function.instr2` (Rejected) SQL capability 'function.instr2' is unavailable for MySQL.
- `function.instr4` (Rejected) SQL capability 'function.instr4' is unavailable for MySQL.
- `function.instrb` (Rejected) SQL capability 'function.instrb' is unavailable for MySQL.
- `function.instrc` (Rejected) SQL capability 'function.instrc' is unavailable for MySQL.
- `function.int2` (Rejected) SQL capability 'function.int2' is unavailable for MySQL.
- `function.int2larger` (Rejected) SQL capability 'function.int2larger' is unavailable for MySQL.
- `function.int2smaller` (Rejected) SQL capability 'function.int2smaller' is unavailable for MySQL.
- `function.int4` (Rejected) SQL capability 'function.int4' is unavailable for MySQL.
- `function.int4inc` (Rejected) SQL capability 'function.int4inc' is unavailable for MySQL.
- `function.int4larger` (Rejected) SQL capability 'function.int4larger' is unavailable for MySQL.
- `function.int4multirange` (Rejected) SQL capability 'function.int4multirange' is unavailable for MySQL.
- `function.int4range` (Rejected) SQL capability 'function.int4range' is unavailable for MySQL.
- `function.int4range_canonical` (Rejected) SQL capability 'function.int4range_canonical' is unavailable for MySQL.
- `function.int4range_subdiff` (Rejected) SQL capability 'function.int4range_subdiff' is unavailable for MySQL.
- `function.int4smaller` (Rejected) SQL capability 'function.int4smaller' is unavailable for MySQL.
- `function.int8` (Rejected) SQL capability 'function.int8' is unavailable for MySQL.
- `function.int8dec` (Rejected) SQL capability 'function.int8dec' is unavailable for MySQL.
- `function.int8inc` (Rejected) SQL capability 'function.int8inc' is unavailable for MySQL.
- `function.int8larger` (Rejected) SQL capability 'function.int8larger' is unavailable for MySQL.
- `function.int8multirange` (Rejected) SQL capability 'function.int8multirange' is unavailable for MySQL.
- `function.int8range` (Rejected) SQL capability 'function.int8range' is unavailable for MySQL.
- `function.int8range_canonical` (Rejected) SQL capability 'function.int8range_canonical' is unavailable for MySQL.
- `function.int8range_subdiff` (Rejected) SQL capability 'function.int8range_subdiff' is unavailable for MySQL.
- `function.int8smaller` (Rejected) SQL capability 'function.int8smaller' is unavailable for MySQL.
- `function.interval` (Rejected) SQL capability 'function.interval' is unavailable for MySQL.
- `function.interval_larger` (Rejected) SQL capability 'function.interval_larger' is unavailable for MySQL.
- `function.interval_smaller` (Rejected) SQL capability 'function.interval_smaller' is unavailable for MySQL.
- `function.is_free_lock` (Supported) Native-only IS_FREE_LOCK accepts 1 argument(s). Types and semantics follow the server.
- `function.is_ipv4` (Supported) Native-only IS_IPV4 accepts 1 argument(s). Types and semantics follow the server.
- `function.is_ipv4_compat` (Supported) Native-only IS_IPV4_COMPAT accepts 1 argument(s). Types and semantics follow the server.
- `function.is_ipv4_mapped` (Supported) Native-only IS_IPV4_MAPPED accepts 1 argument(s). Types and semantics follow the server.
- `function.is_ipv6` (Supported) Native-only IS_IPV6 accepts 1 argument(s). Types and semantics follow the server.
- `function.is_normalized` (Rejected) SQL capability 'function.is_normalized' is unavailable for MySQL.
- `function.is_used_lock` (Supported) Native-only IS_USED_LOCK accepts 1 argument(s). Types and semantics follow the server.
- `function.is_uuid` (Supported) Native-only IS_UUID accepts 1 argument(s). Types and semantics follow the server.
- `function.isclosed` (Rejected) SQL capability 'function.isclosed' is unavailable for MySQL.
- `function.isdate` (Rejected) SQL capability 'function.isdate' is unavailable for MySQL.
- `function.isempty` (Rejected) SQL capability 'function.isempty' is unavailable for MySQL.
- `function.isfinite` (Rejected) SQL capability 'function.isfinite' is unavailable for MySQL.
- `function.ishorizontal` (Rejected) SQL capability 'function.ishorizontal' is unavailable for MySQL.
- `function.isjson` (Rejected) SQL capability 'function.isjson' is unavailable for MySQL.
- `function.isnull` (Supported) Native-only ISNULL accepts 1 argument(s). Types and semantics follow the server.
- `function.isnumeric` (Rejected) SQL capability 'function.isnumeric' is unavailable for MySQL.
- `function.isopen` (Rejected) SQL capability 'function.isopen' is unavailable for MySQL.
- `function.isparallel` (Rejected) SQL capability 'function.isparallel' is unavailable for MySQL.
- `function.isperp` (Rejected) SQL capability 'function.isperp' is unavailable for MySQL.
- `function.isvertical` (Rejected) SQL capability 'function.isvertical' is unavailable for MySQL.
- `function.json` (Rejected) SQL capability 'function.json' is unavailable for MySQL.
- `function.json_agg` (Rejected) SQL capability 'function.json_agg' is unavailable for MySQL.
- `function.json_agg_strict` (Rejected) SQL capability 'function.json_agg_strict' is unavailable for MySQL.
- `function.json_array` (Supported) Native-only JSON_ARRAY accepts at least 0 argument(s). Types and semantics follow the server.
- `function.json_array_append` (Supported) Native-only JSON_ARRAY_APPEND accepts at least 3 arguments with complete key/value or path/value pairs.
- `function.json_array_insert` (Supported) Native-only JSON_ARRAY_INSERT accepts at least 3 arguments with complete key/value or path/value pairs.
- `function.json_array_length` (Rejected) SQL capability 'function.json_array_length' is unavailable for MySQL.
- `function.json_arrayagg` (Supported) Native-only JSON_ARRAYAGG accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.json_build_array` (Rejected) SQL capability 'function.json_build_array' is unavailable for MySQL.
- `function.json_build_object` (Rejected) SQL capability 'function.json_build_object' is unavailable for MySQL.
- `function.json_contains` (Supported) Native-only JSON_CONTAINS accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.json_contains_path` (Supported) Native-only JSON_CONTAINS_PATH accepts at least 3 argument(s). Types and semantics follow the server.
- `function.json_depth` (Supported) Native-only JSON_DEPTH accepts 1 argument(s). Types and semantics follow the server.
- `function.json_equal` (Rejected) SQL capability 'function.json_equal' is unavailable for MySQL.
- `function.json_error_position` (Rejected) SQL capability 'function.json_error_position' is unavailable for MySQL.
- `function.json_extract_path` (Rejected) SQL capability 'function.json_extract_path' is unavailable for MySQL.
- `function.json_extract_path_text` (Rejected) SQL capability 'function.json_extract_path_text' is unavailable for MySQL.
- `function.json_group_array` (Rejected) SQL capability 'function.json_group_array' is unavailable for MySQL.
- `function.json_group_object` (Rejected) SQL capability 'function.json_group_object' is unavailable for MySQL.
- `function.json_insert` (Supported) Native-only JSON_INSERT accepts at least 3 arguments with complete key/value or path/value pairs.
- `function.json_keys` (Supported) Native-only JSON_KEYS accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.json_length` (Supported) Native-only JSON_LENGTH accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.json_merge` (Supported) Native-only JSON_MERGE accepts at least 2 argument(s). Types and semantics follow the server.
- `function.json_merge_patch` (Supported) Native-only JSON_MERGE_PATCH accepts at least 2 argument(s). Types and semantics follow the server.
- `function.json_merge_preserve` (Supported) Native-only JSON_MERGE_PRESERVE accepts at least 2 argument(s). Types and semantics follow the server.
- `function.json_mergepatch` (Rejected) SQL capability 'function.json_mergepatch' is unavailable for MySQL.
- `function.json_modify` (Rejected) SQL capability 'function.json_modify' is unavailable for MySQL.
- `function.json_object` (Supported) Native-only JSON_OBJECT accepts at least 0 arguments with complete key/value or path/value pairs.
- `function.json_object_agg` (Rejected) SQL capability 'function.json_object_agg' is unavailable for MySQL.
- `function.json_object_agg_strict` (Rejected) SQL capability 'function.json_object_agg_strict' is unavailable for MySQL.
- `function.json_object_agg_unique` (Rejected) SQL capability 'function.json_object_agg_unique' is unavailable for MySQL.
- `function.json_object_agg_unique_strict` (Rejected) SQL capability 'function.json_object_agg_unique_strict' is unavailable for MySQL.
- `function.json_objectagg` (Supported) Native-only JSON_OBJECTAGG accepts 2 expression(s) without DISTINCT, FILTER or OVER.
- `function.json_overlaps` (Supported) Native-only JSON_OVERLAPS accepts 2 argument(s). Types and semantics follow the server.
- `function.json_patch` (Rejected) SQL capability 'function.json_patch' is unavailable for MySQL.
- `function.json_pretty` (Supported) Native-only JSON_PRETTY accepts 1 argument(s). Types and semantics follow the server.
- `function.json_query` (Rejected) SQL capability 'function.json_query' is unavailable for MySQL.
- `function.json_quote` (Supported) Native-only JSON_QUOTE accepts 1 argument(s). Types and semantics follow the server.
- `function.json_remove` (Supported) Native-only JSON_REMOVE accepts at least 2 argument(s). Types and semantics follow the server.
- `function.json_replace` (Supported) Native-only JSON_REPLACE accepts at least 3 arguments with complete key/value or path/value pairs.
- `function.json_scalar` (Rejected) SQL capability 'function.json_scalar' is unavailable for MySQL.
- `function.json_schema_valid` (Supported) Native-only JSON_SCHEMA_VALID accepts 2 argument(s). Types and semantics follow the server.
- `function.json_schema_validation_report` (Supported) Native-only JSON_SCHEMA_VALIDATION_REPORT accepts 2 argument(s). Types and semantics follow the server.
- `function.json_search` (Supported) Native-only JSON_SEARCH accepts at least 3 argument(s). Types and semantics follow the server.
- `function.json_serialize` (Rejected) SQL capability 'function.json_serialize' is unavailable for MySQL.
- `function.json_storage_free` (Supported) Native-only JSON_STORAGE_FREE accepts 1 argument(s). Types and semantics follow the server.
- `function.json_storage_size` (Supported) Native-only JSON_STORAGE_SIZE accepts 1 argument(s). Types and semantics follow the server.
- `function.json_strip_nulls` (Rejected) SQL capability 'function.json_strip_nulls' is unavailable for MySQL.
- `function.json_to_tsvector` (Rejected) SQL capability 'function.json_to_tsvector' is unavailable for MySQL.
- `function.json_type` (Supported) Native-only JSON_TYPE accepts 1 argument(s). Types and semantics follow the server.
- `function.json_typeof` (Rejected) SQL capability 'function.json_typeof' is unavailable for MySQL.
- `function.json_unquote` (Rejected) SQL capability 'function.json_unquote' requires MySQL 5.7.13+.
- `function.json_valid` (Supported) Native-only JSON_VALID accepts 1 argument(s). Types and semantics follow the server.
- `function.json_value` (Rejected) SQL capability 'function.json_value' is unavailable for MySQL.
- `function.jsonb` (Rejected) SQL capability 'function.jsonb' is unavailable for MySQL.
- `function.jsonb_agg` (Rejected) SQL capability 'function.jsonb_agg' is unavailable for MySQL.
- `function.jsonb_agg_strict` (Rejected) SQL capability 'function.jsonb_agg_strict' is unavailable for MySQL.
- `function.jsonb_array` (Rejected) SQL capability 'function.jsonb_array' is unavailable for MySQL.
- `function.jsonb_array_length` (Rejected) SQL capability 'function.jsonb_array_length' is unavailable for MySQL.
- `function.jsonb_build_array` (Rejected) SQL capability 'function.jsonb_build_array' is unavailable for MySQL.
- `function.jsonb_build_object` (Rejected) SQL capability 'function.jsonb_build_object' is unavailable for MySQL.
- `function.jsonb_extract` (Rejected) SQL capability 'function.jsonb_extract' is unavailable for MySQL.
- `function.jsonb_extract_path` (Rejected) SQL capability 'function.jsonb_extract_path' is unavailable for MySQL.
- `function.jsonb_extract_path_text` (Rejected) SQL capability 'function.jsonb_extract_path_text' is unavailable for MySQL.
- `function.jsonb_group_array` (Rejected) SQL capability 'function.jsonb_group_array' is unavailable for MySQL.
- `function.jsonb_group_object` (Rejected) SQL capability 'function.jsonb_group_object' is unavailable for MySQL.
- `function.jsonb_insert` (Rejected) SQL capability 'function.jsonb_insert' is unavailable for MySQL.
- `function.jsonb_object` (Rejected) SQL capability 'function.jsonb_object' is unavailable for MySQL.
- `function.jsonb_object_agg` (Rejected) SQL capability 'function.jsonb_object_agg' is unavailable for MySQL.
- `function.jsonb_object_agg_strict` (Rejected) SQL capability 'function.jsonb_object_agg_strict' is unavailable for MySQL.
- `function.jsonb_object_agg_unique` (Rejected) SQL capability 'function.jsonb_object_agg_unique' is unavailable for MySQL.
- `function.jsonb_object_agg_unique_strict` (Rejected) SQL capability 'function.jsonb_object_agg_unique_strict' is unavailable for MySQL.
- `function.jsonb_patch` (Rejected) SQL capability 'function.jsonb_patch' is unavailable for MySQL.
- `function.jsonb_path_exists` (Rejected) SQL capability 'function.jsonb_path_exists' is unavailable for MySQL.
- `function.jsonb_path_exists_opr` (Rejected) SQL capability 'function.jsonb_path_exists_opr' is unavailable for MySQL.
- `function.jsonb_path_exists_tz` (Rejected) SQL capability 'function.jsonb_path_exists_tz' is unavailable for MySQL.
- `function.jsonb_path_match` (Rejected) SQL capability 'function.jsonb_path_match' is unavailable for MySQL.
- `function.jsonb_path_match_opr` (Rejected) SQL capability 'function.jsonb_path_match_opr' is unavailable for MySQL.
- `function.jsonb_path_match_tz` (Rejected) SQL capability 'function.jsonb_path_match_tz' is unavailable for MySQL.
- `function.jsonb_path_query_array` (Rejected) SQL capability 'function.jsonb_path_query_array' is unavailable for MySQL.
- `function.jsonb_path_query_array_tz` (Rejected) SQL capability 'function.jsonb_path_query_array_tz' is unavailable for MySQL.
- `function.jsonb_path_query_first` (Rejected) SQL capability 'function.jsonb_path_query_first' is unavailable for MySQL.
- `function.jsonb_path_query_first_tz` (Rejected) SQL capability 'function.jsonb_path_query_first_tz' is unavailable for MySQL.
- `function.jsonb_pretty` (Rejected) SQL capability 'function.jsonb_pretty' is unavailable for MySQL.
- `function.jsonb_remove` (Rejected) SQL capability 'function.jsonb_remove' is unavailable for MySQL.
- `function.jsonb_replace` (Rejected) SQL capability 'function.jsonb_replace' is unavailable for MySQL.
- `function.jsonb_set` (Rejected) SQL capability 'function.jsonb_set' is unavailable for MySQL.
- `function.jsonb_set_lax` (Rejected) SQL capability 'function.jsonb_set_lax' is unavailable for MySQL.
- `function.jsonb_strip_nulls` (Rejected) SQL capability 'function.jsonb_strip_nulls' is unavailable for MySQL.
- `function.jsonb_to_tsvector` (Rejected) SQL capability 'function.jsonb_to_tsvector' is unavailable for MySQL.
- `function.jsonb_typeof` (Rejected) SQL capability 'function.jsonb_typeof' is unavailable for MySQL.
- `function.julianday` (Rejected) SQL capability 'function.julianday' is unavailable for MySQL.
- `function.justify_days` (Rejected) SQL capability 'function.justify_days' is unavailable for MySQL.
- `function.justify_hours` (Rejected) SQL capability 'function.justify_hours' is unavailable for MySQL.
- `function.justify_interval` (Rejected) SQL capability 'function.justify_interval' is unavailable for MySQL.
- `function.kurtosis_pop` (Rejected) SQL capability 'function.kurtosis_pop' is unavailable for MySQL.
- `function.kurtosis_samp` (Rejected) SQL capability 'function.kurtosis_samp' is unavailable for MySQL.
- `function.l1_distance` (Rejected) SQL capability 'function.l1_distance' is unavailable for MySQL.
- `function.l2_distance` (Rejected) SQL capability 'function.l2_distance' is unavailable for MySQL.
- `function.lag` (Supported) Core models LAG as a Window function with 1 to 3 arguments. Argument, window and provider restrictions still apply.
- `function.lag.negative_offset` (Rejected) SQL capability 'function.lag.negative_offset' is not supported by provider MySQL for this Core plan.
- `function.last_day` (Supported) Native-only LAST_DAY accepts 1 argument(s). Types and semantics follow the server.
- `function.last_insert_id` (Supported) Native-only LAST_INSERT_ID accepts 0 argument(s). Types and semantics follow the server.
- `function.last_insert_rowid` (Rejected) SQL capability 'function.last_insert_rowid' is unavailable for MySQL.
- `function.last_value` (Supported) Core models LAST_VALUE as a Window function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.lcase` (Supported) Native-only LCASE accepts 1 argument(s). Types and semantics follow the server.
- `function.lcm` (Rejected) SQL capability 'function.lcm' is unavailable for MySQL.
- `function.lead` (Supported) Core models LEAD as a Window function with 1 to 3 arguments. Argument, window and provider restrictions still apply.
- `function.lead.negative_offset` (Rejected) SQL capability 'function.lead.negative_offset' is not supported by provider MySQL for this Core plan.
- `function.least` (Supported) Native-only LEAST accepts at least 2 argument(s). Types and semantics follow the server.
- `function.left` (Supported) Native-only LEFT accepts 2 argument(s). Types and semantics follow the server.
- `function.left_shift` (Rejected) SQL capability 'function.left_shift' is unavailable for MySQL.
- `function.length` (Supported) MySQL LENGTH measures bytes and renders as OCTET_LENGTH.
- `function.length2` (Rejected) SQL capability 'function.length2' is unavailable for MySQL.
- `function.length4` (Rejected) SQL capability 'function.length4' is unavailable for MySQL.
- `function.lengthb` (Rejected) SQL capability 'function.lengthb' is unavailable for MySQL.
- `function.lengthc` (Rejected) SQL capability 'function.lengthc' is unavailable for MySQL.
- `function.like` (Rejected) SQL capability 'function.like' is unavailable for MySQL.
- `function.like_escape` (Rejected) SQL capability 'function.like_escape' is unavailable for MySQL.
- `function.likely` (Rejected) SQL capability 'function.likely' is unavailable for MySQL.
- `function.line` (Rejected) SQL capability 'function.line' is unavailable for MySQL.
- `function.ln` (Supported) Native-only LN accepts 1 argument(s). Types and semantics follow the server.
- `function.lnnvl` (Rejected) SQL capability 'function.lnnvl' is unavailable for MySQL.
- `function.log` (Supported) Native-only LOG accepts 1 to 2 argument(s). Base and argument order follow the server.
- `function.log10` (Supported) Native-only LOG10 accepts 1 argument(s). Types and semantics follow the server.
- `function.log2` (Supported) Native-only LOG2 accepts 1 argument(s). Types and semantics follow the server.
- `function.lower` (Supported) Core models LOWER as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.lower_inc` (Rejected) SQL capability 'function.lower_inc' is unavailable for MySQL.
- `function.lower_inf` (Rejected) SQL capability 'function.lower_inf' is unavailable for MySQL.
- `function.lpad` (Supported) Native-only LPAD accepts 3 argument(s). Types and semantics follow the server.
- `function.lseg` (Rejected) SQL capability 'function.lseg' is unavailable for MySQL.
- `function.ltrim` (Supported) Core models LTRIM as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.macaddr` (Rejected) SQL capability 'function.macaddr' is unavailable for MySQL.
- `function.macaddr8` (Rejected) SQL capability 'function.macaddr8' is unavailable for MySQL.
- `function.macaddr8_set7bit` (Rejected) SQL capability 'function.macaddr8_set7bit' is unavailable for MySQL.
- `function.make_date` (Rejected) SQL capability 'function.make_date' is unavailable for MySQL.
- `function.make_dbkey` (Rejected) SQL capability 'function.make_dbkey' is unavailable for MySQL.
- `function.make_interval` (Rejected) SQL capability 'function.make_interval' is unavailable for MySQL.
- `function.make_set` (Supported) Native-only MAKE_SET accepts at least 2 argument(s). Types and semantics follow the server.
- `function.make_time` (Rejected) SQL capability 'function.make_time' is unavailable for MySQL.
- `function.make_timestamp` (Rejected) SQL capability 'function.make_timestamp' is unavailable for MySQL.
- `function.make_timestamptz` (Rejected) SQL capability 'function.make_timestamptz' is unavailable for MySQL.
- `function.makedate` (Supported) Native-only MAKEDATE accepts 2 argument(s). Types and semantics follow the server.
- `function.maketime` (Supported) Native-only MAKETIME accepts 3 argument(s). Types and semantics follow the server.
- `function.masklen` (Rejected) SQL capability 'function.masklen' is unavailable for MySQL.
- `function.max` (Supported) Core models MAX as a Aggregate function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.maxvalue` (Rejected) SQL capability 'function.maxvalue' is unavailable for MySQL.
- `function.mbrcontains` (Supported) Native-only MBRCONTAINS accepts 2 argument(s). Types and semantics follow the server.
- `function.mbrcoveredby` (Supported) Native-only MBRCOVEREDBY accepts 2 argument(s). Types and semantics follow the server.
- `function.mbrcovers` (Supported) Native-only MBRCOVERS accepts 2 argument(s). Types and semantics follow the server.
- `function.mbrdisjoint` (Supported) Native-only MBRDISJOINT accepts 2 argument(s). Types and semantics follow the server.
- `function.mbrequals` (Supported) Native-only MBREQUALS accepts 2 argument(s). Types and semantics follow the server.
- `function.mbrintersects` (Supported) Native-only MBRINTERSECTS accepts 2 argument(s). Types and semantics follow the server.
- `function.mbroverlaps` (Supported) Native-only MBROVERLAPS accepts 2 argument(s). Types and semantics follow the server.
- `function.mbrtouches` (Supported) Native-only MBRTOUCHES accepts 2 argument(s). Types and semantics follow the server.
- `function.mbrwithin` (Supported) Native-only MBRWITHIN accepts 2 argument(s). Types and semantics follow the server.
- `function.md5` (Supported) Native-only MD5 accepts 1 argument(s). Types and semantics follow the server.
- `function.median` (Rejected) SQL capability 'function.median' is unavailable for MySQL.
- `function.mid` (Supported) Native-only MID accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.min` (Supported) Core models MIN as a Aggregate function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.min_scale` (Rejected) SQL capability 'function.min_scale' is unavailable for MySQL.
- `function.minvalue` (Rejected) SQL capability 'function.minvalue' is unavailable for MySQL.
- `function.mod` (Supported) Native-only MOD accepts 2 argument(s). Types and semantics follow the server.
- `function.money` (Rejected) SQL capability 'function.money' is unavailable for MySQL.
- `function.monthname` (Supported) Native-only MONTHNAME accepts 1 argument(s). Types and semantics follow the server.
- `function.months_between` (Rejected) SQL capability 'function.months_between' is unavailable for MySQL.
- `function.multirange` (Rejected) SQL capability 'function.multirange' is unavailable for MySQL.
- `function.name` (Rejected) SQL capability 'function.name' is unavailable for MySQL.
- `function.name_const` (Supported) Native-only NAME_CONST accepts 2 argument(s). Types and semantics follow the server.
- `function.nanvl` (Rejected) SQL capability 'function.nanvl' is unavailable for MySQL.
- `function.nchar` (Rejected) SQL capability 'function.nchar' is unavailable for MySQL.
- `function.nchr` (Rejected) SQL capability 'function.nchr' is unavailable for MySQL.
- `function.netmask` (Rejected) SQL capability 'function.netmask' is unavailable for MySQL.
- `function.network` (Rejected) SQL capability 'function.network' is unavailable for MySQL.
- `function.network_larger` (Rejected) SQL capability 'function.network_larger' is unavailable for MySQL.
- `function.network_smaller` (Rejected) SQL capability 'function.network_smaller' is unavailable for MySQL.
- `function.new_time` (Rejected) SQL capability 'function.new_time' is unavailable for MySQL.
- `function.next_day` (Rejected) SQL capability 'function.next_day' is unavailable for MySQL.
- `function.nls_charset_decl_len` (Rejected) SQL capability 'function.nls_charset_decl_len' is unavailable for MySQL.
- `function.nls_charset_id` (Rejected) SQL capability 'function.nls_charset_id' is unavailable for MySQL.
- `function.nls_charset_name` (Rejected) SQL capability 'function.nls_charset_name' is unavailable for MySQL.
- `function.nls_collation_id` (Rejected) SQL capability 'function.nls_collation_id' is unavailable for MySQL.
- `function.nls_collation_name` (Rejected) SQL capability 'function.nls_collation_name' is unavailable for MySQL.
- `function.nls_initcap` (Rejected) SQL capability 'function.nls_initcap' is unavailable for MySQL.
- `function.nls_lower` (Rejected) SQL capability 'function.nls_lower' is unavailable for MySQL.
- `function.nls_upper` (Rejected) SQL capability 'function.nls_upper' is unavailable for MySQL.
- `function.nlssort` (Rejected) SQL capability 'function.nlssort' is unavailable for MySQL.
- `function.normalize` (Rejected) SQL capability 'function.normalize' is unavailable for MySQL.
- `function.normalize_decfloat` (Rejected) SQL capability 'function.normalize_decfloat' is unavailable for MySQL.
- `function.notlike` (Rejected) SQL capability 'function.notlike' is unavailable for MySQL.
- `function.npoints` (Rejected) SQL capability 'function.npoints' is unavailable for MySQL.
- `function.nth_value` (Supported) Core models NTH_VALUE as a Window function with 2 to 2 arguments. Argument, window and provider restrictions still apply.
- `function.ntile` (Supported) Core models NTILE as a Window function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.nullif` (Supported) Core models NULLIF as a Scalar function with 2 to 2 arguments. Argument, window and provider restrictions still apply.
- `function.num_nonnulls` (Rejected) SQL capability 'function.num_nonnulls' is unavailable for MySQL.
- `function.num_nulls` (Rejected) SQL capability 'function.num_nulls' is unavailable for MySQL.
- `function.numeric` (Rejected) SQL capability 'function.numeric' is unavailable for MySQL.
- `function.numeric_div_trunc` (Rejected) SQL capability 'function.numeric_div_trunc' is unavailable for MySQL.
- `function.numeric_exp` (Rejected) SQL capability 'function.numeric_exp' is unavailable for MySQL.
- `function.numeric_inc` (Rejected) SQL capability 'function.numeric_inc' is unavailable for MySQL.
- `function.numeric_larger` (Rejected) SQL capability 'function.numeric_larger' is unavailable for MySQL.
- `function.numeric_ln` (Rejected) SQL capability 'function.numeric_ln' is unavailable for MySQL.
- `function.numeric_log` (Rejected) SQL capability 'function.numeric_log' is unavailable for MySQL.
- `function.numeric_smaller` (Rejected) SQL capability 'function.numeric_smaller' is unavailable for MySQL.
- `function.numeric_sqrt` (Rejected) SQL capability 'function.numeric_sqrt' is unavailable for MySQL.
- `function.nummultirange` (Rejected) SQL capability 'function.nummultirange' is unavailable for MySQL.
- `function.numnode` (Rejected) SQL capability 'function.numnode' is unavailable for MySQL.
- `function.numrange` (Rejected) SQL capability 'function.numrange' is unavailable for MySQL.
- `function.numrange_subdiff` (Rejected) SQL capability 'function.numrange_subdiff' is unavailable for MySQL.
- `function.numtodsinterval` (Rejected) SQL capability 'function.numtodsinterval' is unavailable for MySQL.
- `function.numtoyminterval` (Rejected) SQL capability 'function.numtoyminterval' is unavailable for MySQL.
- `function.nvl2` (Rejected) SQL capability 'function.nvl2' is unavailable for MySQL.
- `function.obj_description` (Rejected) SQL capability 'function.obj_description' is unavailable for MySQL.
- `function.oct` (Supported) Native-only OCT accepts 1 argument(s). Types and semantics follow the server.
- `function.octet_length` (Supported) Native-only OCTET_LENGTH accepts 1 argument(s). Types and semantics follow the server.
- `function.oid` (Rejected) SQL capability 'function.oid' is unavailable for MySQL.
- `function.oidlarger` (Rejected) SQL capability 'function.oidlarger' is unavailable for MySQL.
- `function.oidsmaller` (Rejected) SQL capability 'function.oidsmaller' is unavailable for MySQL.
- `function.ora_hash` (Rejected) SQL capability 'function.ora_hash' is unavailable for MySQL.
- `function.oracle_sysdate` (Rejected) Oracle SYSDATE is native-only because its server-clock DATE semantics are not interchangeable with provider current-timestamp functions.
- `function.ord` (Supported) Native-only ORD accepts 1 argument(s). Types and semantics follow the server.
- `function.overlaps` (Rejected) SQL capability 'function.overlaps' is unavailable for MySQL.
- `function.overlay` (Rejected) SQL capability 'function.overlay' is unavailable for MySQL.
- `function.parse_ident` (Rejected) SQL capability 'function.parse_ident' is unavailable for MySQL.
- `function.path` (Rejected) SQL capability 'function.path' is unavailable for MySQL.
- `function.patindex` (Rejected) SQL capability 'function.patindex' is unavailable for MySQL.
- `function.pclose` (Rejected) SQL capability 'function.pclose' is unavailable for MySQL.
- `function.percent_rank` (Supported) Core models PERCENT_RANK as a Window function with 0 to 0 arguments. Argument, window and provider restrictions still apply.
- `function.period_add` (Supported) Native-only PERIOD_ADD accepts 2 argument(s). Types and semantics follow the server.
- `function.period_diff` (Supported) Native-only PERIOD_DIFF accepts 2 argument(s). Types and semantics follow the server.
- `function.pg_backend_pid` (Rejected) SQL capability 'function.pg_backend_pid' is unavailable for MySQL.
- `function.pg_basetype` (Rejected) SQL capability 'function.pg_basetype' is unavailable for MySQL.
- `function.pg_blocking_pids` (Rejected) SQL capability 'function.pg_blocking_pids' is unavailable for MySQL.
- `function.pg_char_to_encoding` (Rejected) SQL capability 'function.pg_char_to_encoding' is unavailable for MySQL.
- `function.pg_client_encoding` (Rejected) SQL capability 'function.pg_client_encoding' is unavailable for MySQL.
- `function.pg_collation_actual_version` (Rejected) SQL capability 'function.pg_collation_actual_version' is unavailable for MySQL.
- `function.pg_collation_for` (Rejected) SQL capability 'function.pg_collation_for' is unavailable for MySQL.
- `function.pg_collation_is_visible` (Rejected) SQL capability 'function.pg_collation_is_visible' is unavailable for MySQL.
- `function.pg_column_compression` (Rejected) SQL capability 'function.pg_column_compression' is unavailable for MySQL.
- `function.pg_column_is_updatable` (Rejected) SQL capability 'function.pg_column_is_updatable' is unavailable for MySQL.
- `function.pg_column_size` (Rejected) SQL capability 'function.pg_column_size' is unavailable for MySQL.
- `function.pg_column_toast_chunk_id` (Rejected) SQL capability 'function.pg_column_toast_chunk_id' is unavailable for MySQL.
- `function.pg_conf_load_time` (Rejected) SQL capability 'function.pg_conf_load_time' is unavailable for MySQL.
- `function.pg_conversion_is_visible` (Rejected) SQL capability 'function.pg_conversion_is_visible' is unavailable for MySQL.
- `function.pg_current_snapshot` (Rejected) SQL capability 'function.pg_current_snapshot' is unavailable for MySQL.
- `function.pg_current_wal_flush_lsn` (Rejected) SQL capability 'function.pg_current_wal_flush_lsn' is unavailable for MySQL.
- `function.pg_current_wal_insert_lsn` (Rejected) SQL capability 'function.pg_current_wal_insert_lsn' is unavailable for MySQL.
- `function.pg_current_wal_lsn` (Rejected) SQL capability 'function.pg_current_wal_lsn' is unavailable for MySQL.
- `function.pg_database_collation_actual_version` (Rejected) SQL capability 'function.pg_database_collation_actual_version' is unavailable for MySQL.
- `function.pg_database_size` (Rejected) SQL capability 'function.pg_database_size' is unavailable for MySQL.
- `function.pg_describe_object` (Rejected) SQL capability 'function.pg_describe_object' is unavailable for MySQL.
- `function.pg_encoding_max_length` (Rejected) SQL capability 'function.pg_encoding_max_length' is unavailable for MySQL.
- `function.pg_encoding_to_char` (Rejected) SQL capability 'function.pg_encoding_to_char' is unavailable for MySQL.
- `function.pg_function_is_visible` (Rejected) SQL capability 'function.pg_function_is_visible' is unavailable for MySQL.
- `function.pg_get_function_arg_default` (Rejected) SQL capability 'function.pg_get_function_arg_default' is unavailable for MySQL.
- `function.pg_get_function_arguments` (Rejected) SQL capability 'function.pg_get_function_arguments' is unavailable for MySQL.
- `function.pg_get_function_identity_arguments` (Rejected) SQL capability 'function.pg_get_function_identity_arguments' is unavailable for MySQL.
- `function.pg_get_function_result` (Rejected) SQL capability 'function.pg_get_function_result' is unavailable for MySQL.
- `function.pg_get_function_sqlbody` (Rejected) SQL capability 'function.pg_get_function_sqlbody' is unavailable for MySQL.
- `function.pg_get_functiondef` (Rejected) SQL capability 'function.pg_get_functiondef' is unavailable for MySQL.
- `function.pg_get_partition_constraintdef` (Rejected) SQL capability 'function.pg_get_partition_constraintdef' is unavailable for MySQL.
- `function.pg_get_partkeydef` (Rejected) SQL capability 'function.pg_get_partkeydef' is unavailable for MySQL.
- `function.pg_get_replica_identity_index` (Rejected) SQL capability 'function.pg_get_replica_identity_index' is unavailable for MySQL.
- `function.pg_get_serial_sequence` (Rejected) SQL capability 'function.pg_get_serial_sequence' is unavailable for MySQL.
- `function.pg_get_statisticsobjdef` (Rejected) SQL capability 'function.pg_get_statisticsobjdef' is unavailable for MySQL.
- `function.pg_get_statisticsobjdef_columns` (Rejected) SQL capability 'function.pg_get_statisticsobjdef_columns' is unavailable for MySQL.
- `function.pg_get_statisticsobjdef_expressions` (Rejected) SQL capability 'function.pg_get_statisticsobjdef_expressions' is unavailable for MySQL.
- `function.pg_get_userbyid` (Rejected) SQL capability 'function.pg_get_userbyid' is unavailable for MySQL.
- `function.pg_has_role` (Rejected) SQL capability 'function.pg_has_role' is unavailable for MySQL.
- `function.pg_index_column_has_property` (Rejected) SQL capability 'function.pg_index_column_has_property' is unavailable for MySQL.
- `function.pg_index_has_property` (Rejected) SQL capability 'function.pg_index_has_property' is unavailable for MySQL.
- `function.pg_indexam_has_property` (Rejected) SQL capability 'function.pg_indexam_has_property' is unavailable for MySQL.
- `function.pg_indexes_size` (Rejected) SQL capability 'function.pg_indexes_size' is unavailable for MySQL.
- `function.pg_input_error_info` (Rejected) SQL capability 'function.pg_input_error_info' is unavailable for MySQL.
- `function.pg_input_is_valid` (Rejected) SQL capability 'function.pg_input_is_valid' is unavailable for MySQL.
- `function.pg_is_in_recovery` (Rejected) SQL capability 'function.pg_is_in_recovery' is unavailable for MySQL.
- `function.pg_is_other_temp_schema` (Rejected) SQL capability 'function.pg_is_other_temp_schema' is unavailable for MySQL.
- `function.pg_jit_available` (Rejected) SQL capability 'function.pg_jit_available' is unavailable for MySQL.
- `function.pg_last_wal_receive_lsn` (Rejected) SQL capability 'function.pg_last_wal_receive_lsn' is unavailable for MySQL.
- `function.pg_last_wal_replay_lsn` (Rejected) SQL capability 'function.pg_last_wal_replay_lsn' is unavailable for MySQL.
- `function.pg_last_xact_replay_timestamp` (Rejected) SQL capability 'function.pg_last_xact_replay_timestamp' is unavailable for MySQL.
- `function.pg_lsn` (Rejected) SQL capability 'function.pg_lsn' is unavailable for MySQL.
- `function.pg_lsn_larger` (Rejected) SQL capability 'function.pg_lsn_larger' is unavailable for MySQL.
- `function.pg_lsn_smaller` (Rejected) SQL capability 'function.pg_lsn_smaller' is unavailable for MySQL.
- `function.pg_my_temp_schema` (Rejected) SQL capability 'function.pg_my_temp_schema' is unavailable for MySQL.
- `function.pg_notification_queue_usage` (Rejected) SQL capability 'function.pg_notification_queue_usage' is unavailable for MySQL.
- `function.pg_opclass_is_visible` (Rejected) SQL capability 'function.pg_opclass_is_visible' is unavailable for MySQL.
- `function.pg_operator_is_visible` (Rejected) SQL capability 'function.pg_operator_is_visible' is unavailable for MySQL.
- `function.pg_opfamily_is_visible` (Rejected) SQL capability 'function.pg_opfamily_is_visible' is unavailable for MySQL.
- `function.pg_partition_root` (Rejected) SQL capability 'function.pg_partition_root' is unavailable for MySQL.
- `function.pg_postmaster_start_time` (Rejected) SQL capability 'function.pg_postmaster_start_time' is unavailable for MySQL.
- `function.pg_relation_filenode` (Rejected) SQL capability 'function.pg_relation_filenode' is unavailable for MySQL.
- `function.pg_relation_filepath` (Rejected) SQL capability 'function.pg_relation_filepath' is unavailable for MySQL.
- `function.pg_relation_is_publishable` (Rejected) SQL capability 'function.pg_relation_is_publishable' is unavailable for MySQL.
- `function.pg_relation_is_updatable` (Rejected) SQL capability 'function.pg_relation_is_updatable' is unavailable for MySQL.
- `function.pg_relation_size` (Rejected) SQL capability 'function.pg_relation_size' is unavailable for MySQL.
- `function.pg_safe_snapshot_blocking_pids` (Rejected) SQL capability 'function.pg_safe_snapshot_blocking_pids' is unavailable for MySQL.
- `function.pg_settings_get_flags` (Rejected) SQL capability 'function.pg_settings_get_flags' is unavailable for MySQL.
- `function.pg_size_bytes` (Rejected) SQL capability 'function.pg_size_bytes' is unavailable for MySQL.
- `function.pg_size_pretty` (Rejected) SQL capability 'function.pg_size_pretty' is unavailable for MySQL.
- `function.pg_snapshot_xmax` (Rejected) SQL capability 'function.pg_snapshot_xmax' is unavailable for MySQL.
- `function.pg_snapshot_xmin` (Rejected) SQL capability 'function.pg_snapshot_xmin' is unavailable for MySQL.
- `function.pg_stat_get_analyze_count` (Rejected) SQL capability 'function.pg_stat_get_analyze_count' is unavailable for MySQL.
- `function.pg_stat_get_autoanalyze_count` (Rejected) SQL capability 'function.pg_stat_get_autoanalyze_count' is unavailable for MySQL.
- `function.pg_stat_get_autovacuum_count` (Rejected) SQL capability 'function.pg_stat_get_autovacuum_count' is unavailable for MySQL.
- `function.pg_stat_get_backend_activity_start` (Rejected) SQL capability 'function.pg_stat_get_backend_activity_start' is unavailable for MySQL.
- `function.pg_stat_get_backend_client_port` (Rejected) SQL capability 'function.pg_stat_get_backend_client_port' is unavailable for MySQL.
- `function.pg_stat_get_backend_dbid` (Rejected) SQL capability 'function.pg_stat_get_backend_dbid' is unavailable for MySQL.
- `function.pg_stat_get_backend_pid` (Rejected) SQL capability 'function.pg_stat_get_backend_pid' is unavailable for MySQL.
- `function.pg_stat_get_backend_start` (Rejected) SQL capability 'function.pg_stat_get_backend_start' is unavailable for MySQL.
- `function.pg_stat_get_backend_userid` (Rejected) SQL capability 'function.pg_stat_get_backend_userid' is unavailable for MySQL.
- `function.pg_stat_get_backend_wait_event` (Rejected) SQL capability 'function.pg_stat_get_backend_wait_event' is unavailable for MySQL.
- `function.pg_stat_get_backend_wait_event_type` (Rejected) SQL capability 'function.pg_stat_get_backend_wait_event_type' is unavailable for MySQL.
- `function.pg_stat_get_backend_xact_start` (Rejected) SQL capability 'function.pg_stat_get_backend_xact_start' is unavailable for MySQL.
- `function.pg_stat_get_bgwriter_buf_written_clean` (Rejected) SQL capability 'function.pg_stat_get_bgwriter_buf_written_clean' is unavailable for MySQL.
- `function.pg_stat_get_bgwriter_maxwritten_clean` (Rejected) SQL capability 'function.pg_stat_get_bgwriter_maxwritten_clean' is unavailable for MySQL.
- `function.pg_stat_get_blocks_fetched` (Rejected) SQL capability 'function.pg_stat_get_blocks_fetched' is unavailable for MySQL.
- `function.pg_stat_get_blocks_hit` (Rejected) SQL capability 'function.pg_stat_get_blocks_hit' is unavailable for MySQL.
- `function.pg_stat_get_buf_alloc` (Rejected) SQL capability 'function.pg_stat_get_buf_alloc' is unavailable for MySQL.
- `function.pg_stat_get_checkpointer_buffers_written` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_buffers_written' is unavailable for MySQL.
- `function.pg_stat_get_checkpointer_num_requested` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_num_requested' is unavailable for MySQL.
- `function.pg_stat_get_checkpointer_num_timed` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_num_timed' is unavailable for MySQL.
- `function.pg_stat_get_checkpointer_restartpoints_performed` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_restartpoints_performed' is unavailable for MySQL.
- `function.pg_stat_get_checkpointer_restartpoints_requested` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_restartpoints_requested' is unavailable for MySQL.
- `function.pg_stat_get_checkpointer_restartpoints_timed` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_restartpoints_timed' is unavailable for MySQL.
- `function.pg_stat_get_checkpointer_sync_time` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_sync_time' is unavailable for MySQL.
- `function.pg_stat_get_checkpointer_write_time` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_write_time' is unavailable for MySQL.
- `function.pg_stat_get_db_active_time` (Rejected) SQL capability 'function.pg_stat_get_db_active_time' is unavailable for MySQL.
- `function.pg_stat_get_db_blk_read_time` (Rejected) SQL capability 'function.pg_stat_get_db_blk_read_time' is unavailable for MySQL.
- `function.pg_stat_get_db_blk_write_time` (Rejected) SQL capability 'function.pg_stat_get_db_blk_write_time' is unavailable for MySQL.
- `function.pg_stat_get_db_blocks_fetched` (Rejected) SQL capability 'function.pg_stat_get_db_blocks_fetched' is unavailable for MySQL.
- `function.pg_stat_get_db_blocks_hit` (Rejected) SQL capability 'function.pg_stat_get_db_blocks_hit' is unavailable for MySQL.
- `function.pg_stat_get_db_checksum_failures` (Rejected) SQL capability 'function.pg_stat_get_db_checksum_failures' is unavailable for MySQL.
- `function.pg_stat_get_db_checksum_last_failure` (Rejected) SQL capability 'function.pg_stat_get_db_checksum_last_failure' is unavailable for MySQL.
- `function.pg_stat_get_db_conflict_all` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_all' is unavailable for MySQL.
- `function.pg_stat_get_db_conflict_bufferpin` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_bufferpin' is unavailable for MySQL.
- `function.pg_stat_get_db_conflict_lock` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_lock' is unavailable for MySQL.
- `function.pg_stat_get_db_conflict_logicalslot` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_logicalslot' is unavailable for MySQL.
- `function.pg_stat_get_db_conflict_snapshot` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_snapshot' is unavailable for MySQL.
- `function.pg_stat_get_db_conflict_startup_deadlock` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_startup_deadlock' is unavailable for MySQL.
- `function.pg_stat_get_db_conflict_tablespace` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_tablespace' is unavailable for MySQL.
- `function.pg_stat_get_db_deadlocks` (Rejected) SQL capability 'function.pg_stat_get_db_deadlocks' is unavailable for MySQL.
- `function.pg_stat_get_db_idle_in_transaction_time` (Rejected) SQL capability 'function.pg_stat_get_db_idle_in_transaction_time' is unavailable for MySQL.
- `function.pg_stat_get_db_numbackends` (Rejected) SQL capability 'function.pg_stat_get_db_numbackends' is unavailable for MySQL.
- `function.pg_stat_get_db_session_time` (Rejected) SQL capability 'function.pg_stat_get_db_session_time' is unavailable for MySQL.
- `function.pg_stat_get_db_sessions` (Rejected) SQL capability 'function.pg_stat_get_db_sessions' is unavailable for MySQL.
- `function.pg_stat_get_db_sessions_abandoned` (Rejected) SQL capability 'function.pg_stat_get_db_sessions_abandoned' is unavailable for MySQL.
- `function.pg_stat_get_db_sessions_fatal` (Rejected) SQL capability 'function.pg_stat_get_db_sessions_fatal' is unavailable for MySQL.
- `function.pg_stat_get_db_sessions_killed` (Rejected) SQL capability 'function.pg_stat_get_db_sessions_killed' is unavailable for MySQL.
- `function.pg_stat_get_db_stat_reset_time` (Rejected) SQL capability 'function.pg_stat_get_db_stat_reset_time' is unavailable for MySQL.
- `function.pg_stat_get_db_temp_bytes` (Rejected) SQL capability 'function.pg_stat_get_db_temp_bytes' is unavailable for MySQL.
- `function.pg_stat_get_db_temp_files` (Rejected) SQL capability 'function.pg_stat_get_db_temp_files' is unavailable for MySQL.
- `function.pg_stat_get_db_tuples_deleted` (Rejected) SQL capability 'function.pg_stat_get_db_tuples_deleted' is unavailable for MySQL.
- `function.pg_stat_get_db_tuples_fetched` (Rejected) SQL capability 'function.pg_stat_get_db_tuples_fetched' is unavailable for MySQL.
- `function.pg_stat_get_db_tuples_inserted` (Rejected) SQL capability 'function.pg_stat_get_db_tuples_inserted' is unavailable for MySQL.
- `function.pg_stat_get_db_tuples_returned` (Rejected) SQL capability 'function.pg_stat_get_db_tuples_returned' is unavailable for MySQL.
- `function.pg_stat_get_db_tuples_updated` (Rejected) SQL capability 'function.pg_stat_get_db_tuples_updated' is unavailable for MySQL.
- `function.pg_stat_get_db_xact_commit` (Rejected) SQL capability 'function.pg_stat_get_db_xact_commit' is unavailable for MySQL.
- `function.pg_stat_get_db_xact_rollback` (Rejected) SQL capability 'function.pg_stat_get_db_xact_rollback' is unavailable for MySQL.
- `function.pg_stat_get_dead_tuples` (Rejected) SQL capability 'function.pg_stat_get_dead_tuples' is unavailable for MySQL.
- `function.pg_stat_get_function_calls` (Rejected) SQL capability 'function.pg_stat_get_function_calls' is unavailable for MySQL.
- `function.pg_stat_get_function_self_time` (Rejected) SQL capability 'function.pg_stat_get_function_self_time' is unavailable for MySQL.
- `function.pg_stat_get_function_total_time` (Rejected) SQL capability 'function.pg_stat_get_function_total_time' is unavailable for MySQL.
- `function.pg_stat_get_ins_since_vacuum` (Rejected) SQL capability 'function.pg_stat_get_ins_since_vacuum' is unavailable for MySQL.
- `function.pg_stat_get_last_analyze_time` (Rejected) SQL capability 'function.pg_stat_get_last_analyze_time' is unavailable for MySQL.
- `function.pg_stat_get_last_autoanalyze_time` (Rejected) SQL capability 'function.pg_stat_get_last_autoanalyze_time' is unavailable for MySQL.
- `function.pg_stat_get_last_autovacuum_time` (Rejected) SQL capability 'function.pg_stat_get_last_autovacuum_time' is unavailable for MySQL.
- `function.pg_stat_get_last_vacuum_time` (Rejected) SQL capability 'function.pg_stat_get_last_vacuum_time' is unavailable for MySQL.
- `function.pg_stat_get_lastscan` (Rejected) SQL capability 'function.pg_stat_get_lastscan' is unavailable for MySQL.
- `function.pg_stat_get_live_tuples` (Rejected) SQL capability 'function.pg_stat_get_live_tuples' is unavailable for MySQL.
- `function.pg_stat_get_mod_since_analyze` (Rejected) SQL capability 'function.pg_stat_get_mod_since_analyze' is unavailable for MySQL.
- `function.pg_stat_get_numscans` (Rejected) SQL capability 'function.pg_stat_get_numscans' is unavailable for MySQL.
- `function.pg_stat_get_snapshot_timestamp` (Rejected) SQL capability 'function.pg_stat_get_snapshot_timestamp' is unavailable for MySQL.
- `function.pg_stat_get_tuples_deleted` (Rejected) SQL capability 'function.pg_stat_get_tuples_deleted' is unavailable for MySQL.
- `function.pg_stat_get_tuples_fetched` (Rejected) SQL capability 'function.pg_stat_get_tuples_fetched' is unavailable for MySQL.
- `function.pg_stat_get_tuples_hot_updated` (Rejected) SQL capability 'function.pg_stat_get_tuples_hot_updated' is unavailable for MySQL.
- `function.pg_stat_get_tuples_inserted` (Rejected) SQL capability 'function.pg_stat_get_tuples_inserted' is unavailable for MySQL.
- `function.pg_stat_get_tuples_newpage_updated` (Rejected) SQL capability 'function.pg_stat_get_tuples_newpage_updated' is unavailable for MySQL.
- `function.pg_stat_get_tuples_returned` (Rejected) SQL capability 'function.pg_stat_get_tuples_returned' is unavailable for MySQL.
- `function.pg_stat_get_tuples_updated` (Rejected) SQL capability 'function.pg_stat_get_tuples_updated' is unavailable for MySQL.
- `function.pg_stat_get_vacuum_count` (Rejected) SQL capability 'function.pg_stat_get_vacuum_count' is unavailable for MySQL.
- `function.pg_stat_get_xact_blocks_fetched` (Rejected) SQL capability 'function.pg_stat_get_xact_blocks_fetched' is unavailable for MySQL.
- `function.pg_stat_get_xact_blocks_hit` (Rejected) SQL capability 'function.pg_stat_get_xact_blocks_hit' is unavailable for MySQL.
- `function.pg_stat_get_xact_function_calls` (Rejected) SQL capability 'function.pg_stat_get_xact_function_calls' is unavailable for MySQL.
- `function.pg_stat_get_xact_function_self_time` (Rejected) SQL capability 'function.pg_stat_get_xact_function_self_time' is unavailable for MySQL.
- `function.pg_stat_get_xact_function_total_time` (Rejected) SQL capability 'function.pg_stat_get_xact_function_total_time' is unavailable for MySQL.
- `function.pg_stat_get_xact_numscans` (Rejected) SQL capability 'function.pg_stat_get_xact_numscans' is unavailable for MySQL.
- `function.pg_stat_get_xact_tuples_deleted` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_deleted' is unavailable for MySQL.
- `function.pg_stat_get_xact_tuples_fetched` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_fetched' is unavailable for MySQL.
- `function.pg_stat_get_xact_tuples_hot_updated` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_hot_updated' is unavailable for MySQL.
- `function.pg_stat_get_xact_tuples_inserted` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_inserted' is unavailable for MySQL.
- `function.pg_stat_get_xact_tuples_newpage_updated` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_newpage_updated' is unavailable for MySQL.
- `function.pg_stat_get_xact_tuples_returned` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_returned' is unavailable for MySQL.
- `function.pg_stat_get_xact_tuples_updated` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_updated' is unavailable for MySQL.
- `function.pg_statistics_obj_is_visible` (Rejected) SQL capability 'function.pg_statistics_obj_is_visible' is unavailable for MySQL.
- `function.pg_table_is_visible` (Rejected) SQL capability 'function.pg_table_is_visible' is unavailable for MySQL.
- `function.pg_table_size` (Rejected) SQL capability 'function.pg_table_size' is unavailable for MySQL.
- `function.pg_tablespace_size` (Rejected) SQL capability 'function.pg_tablespace_size' is unavailable for MySQL.
- `function.pg_total_relation_size` (Rejected) SQL capability 'function.pg_total_relation_size' is unavailable for MySQL.
- `function.pg_trigger_depth` (Rejected) SQL capability 'function.pg_trigger_depth' is unavailable for MySQL.
- `function.pg_ts_config_is_visible` (Rejected) SQL capability 'function.pg_ts_config_is_visible' is unavailable for MySQL.
- `function.pg_ts_dict_is_visible` (Rejected) SQL capability 'function.pg_ts_dict_is_visible' is unavailable for MySQL.
- `function.pg_ts_parser_is_visible` (Rejected) SQL capability 'function.pg_ts_parser_is_visible' is unavailable for MySQL.
- `function.pg_ts_template_is_visible` (Rejected) SQL capability 'function.pg_ts_template_is_visible' is unavailable for MySQL.
- `function.pg_type_is_visible` (Rejected) SQL capability 'function.pg_type_is_visible' is unavailable for MySQL.
- `function.pg_typeof` (Rejected) SQL capability 'function.pg_typeof' is unavailable for MySQL.
- `function.pg_visible_in_snapshot` (Rejected) SQL capability 'function.pg_visible_in_snapshot' is unavailable for MySQL.
- `function.pg_wal_lsn_diff` (Rejected) SQL capability 'function.pg_wal_lsn_diff' is unavailable for MySQL.
- `function.pg_walfile_name` (Rejected) SQL capability 'function.pg_walfile_name' is unavailable for MySQL.
- `function.phraseto_tsquery` (Rejected) SQL capability 'function.phraseto_tsquery' is unavailable for MySQL.
- `function.pi` (Supported) Native-only PI accepts 0 argument(s). Types and semantics follow the server.
- `function.plainto_tsquery` (Rejected) SQL capability 'function.plainto_tsquery' is unavailable for MySQL.
- `function.point` (Rejected) SQL capability 'function.point' is unavailable for MySQL.
- `function.polygon` (Rejected) SQL capability 'function.polygon' is unavailable for MySQL.
- `function.popen` (Rejected) SQL capability 'function.popen' is unavailable for MySQL.
- `function.position` (Supported) POSITION(needle IN haystack) uses the canonical string-search operation. Firebird also accepts comma syntax and a native-only optional start position.
- `function.pow` (Supported) Native-only POW accepts 2 argument(s). Types and semantics follow the server.
- `function.power` (Supported) Native-only POWER accepts 2 argument(s). Types and semantics follow the server.
- `function.printf` (Rejected) SQL capability 'function.printf' is unavailable for MySQL.
- `function.ps_current_thread_id` (Rejected) SQL capability 'function.ps_current_thread_id' requires MySQL 8.0.16+.
- `function.ps_thread_id` (Rejected) SQL capability 'function.ps_thread_id' requires MySQL 8.0.16+.
- `function.qualified` (Supported) Provider-native qualified function identifiers preserve database/schema/package qualification for same-provider compilation. Cross-provider namespace identity remains fail-closed rather than being silently reinterpreted.
- `function.quantize` (Rejected) SQL capability 'function.quantize' is unavailable for MySQL.
- `function.querytree` (Rejected) SQL capability 'function.querytree' is unavailable for MySQL.
- `function.quote` (Supported) Native-only QUOTE accepts 1 argument(s). Types and semantics follow the server.
- `function.quote_ident` (Rejected) SQL capability 'function.quote_ident' is unavailable for MySQL.
- `function.quote_literal` (Rejected) SQL capability 'function.quote_literal' is unavailable for MySQL.
- `function.quote_nullable` (Rejected) SQL capability 'function.quote_nullable' is unavailable for MySQL.
- `function.quoted_identifier` (Supported) Provider-native quoted function identifiers preserve per-part quote intent and case-sensitive identity for same-provider compilation. Cross-provider quoted function identity remains fail-closed because delimiter, case-folding, and namespace semantics are provider-bound.
- `function.quotename` (Rejected) SQL capability 'function.quotename' is unavailable for MySQL.
- `function.radians` (Supported) Native-only RADIANS accepts 1 argument(s). Types and semantics follow the server.
- `function.radius` (Rejected) SQL capability 'function.radius' is unavailable for MySQL.
- `function.rand` (Supported) Native RAND() with no seed.
- `function.random_bytes` (Supported) Native-only RANDOM_BYTES accepts 1 argument(s). Types and semantics follow the server.
- `function.randomblob` (Rejected) SQL capability 'function.randomblob' is unavailable for MySQL.
- `function.range_agg` (Rejected) SQL capability 'function.range_agg' is unavailable for MySQL.
- `function.range_intersect_agg` (Rejected) SQL capability 'function.range_intersect_agg' is unavailable for MySQL.
- `function.range_merge` (Rejected) SQL capability 'function.range_merge' is unavailable for MySQL.
- `function.rank` (Supported) Core models RANK as a Window function with 0 to 0 arguments. Argument, window and provider restrictions still apply.
- `function.raw_to_uuid` (Rejected) SQL capability 'function.raw_to_uuid' is unavailable for MySQL.
- `function.rawtohex` (Rejected) SQL capability 'function.rawtohex' is unavailable for MySQL.
- `function.rawtonhex` (Rejected) SQL capability 'function.rawtonhex' is unavailable for MySQL.
- `function.rdb$role_in_use` (Rejected) SQL capability 'function.rdb$role_in_use' is unavailable for MySQL.
- `function.regexp_count` (Rejected) SQL capability 'function.regexp_count' is unavailable for MySQL.
- `function.regexp_instr` (Supported) Native-only REGEXP_INSTR accepts 2 to 6 argument(s). Types and semantics follow the server.
- `function.regexp_match` (Rejected) SQL capability 'function.regexp_match' is unavailable for MySQL.
- `function.regexp_replace` (Supported) Native-only REGEXP_REPLACE accepts 3 to 6 argument(s). Types and semantics follow the server.
- `function.regexp_split_to_array` (Rejected) SQL capability 'function.regexp_split_to_array' is unavailable for MySQL.
- `function.regexp_substr` (Supported) Native-only REGEXP_SUBSTR accepts 2 to 5 argument(s). Types and semantics follow the server.
- `function.regr_avgx` (Rejected) SQL capability 'function.regr_avgx' is unavailable for MySQL.
- `function.regr_avgy` (Rejected) SQL capability 'function.regr_avgy' is unavailable for MySQL.
- `function.regr_count` (Rejected) SQL capability 'function.regr_count' is unavailable for MySQL.
- `function.regr_intercept` (Rejected) SQL capability 'function.regr_intercept' is unavailable for MySQL.
- `function.regr_r2` (Rejected) SQL capability 'function.regr_r2' is unavailable for MySQL.
- `function.regr_slope` (Rejected) SQL capability 'function.regr_slope' is unavailable for MySQL.
- `function.regr_sxx` (Rejected) SQL capability 'function.regr_sxx' is unavailable for MySQL.
- `function.regr_sxy` (Rejected) SQL capability 'function.regr_sxy' is unavailable for MySQL.
- `function.regr_syy` (Rejected) SQL capability 'function.regr_syy' is unavailable for MySQL.
- `function.remainder` (Rejected) SQL capability 'function.remainder' is unavailable for MySQL.
- `function.replace` (Supported) Native-only REPLACE accepts three arguments. Oracle also accepts two. Cross-provider collation, NULL and truncation semantics are not guaranteed.
- `function.reverse` (Supported) Native-only REVERSE accepts 1 argument(s). Types and semantics follow the server.
- `function.right` (Supported) Native-only RIGHT accepts 2 argument(s). Types and semantics follow the server.
- `function.right_shift` (Rejected) SQL capability 'function.right_shift' is unavailable for MySQL.
- `function.roles_graphml` (Rejected) SQL capability 'function.roles_graphml' requires MySQL 8.0.0+.
- `function.round` (Supported) Core models ROUND as a Scalar function with 1 to 2 arguments. Argument, window and provider restrictions still apply.
- `function.round.one_argument` (Supported) One-argument ROUND uses an explicit zero scale on SQL Server. Numeric result types and tie handling follow the target.
- `function.round_ties_to_even` (Rejected) SQL capability 'function.round_ties_to_even' is unavailable for MySQL.
- `function.row_number` (Supported) Core models ROW_NUMBER as a Window function with 0 to 0 arguments. Argument, window and provider restrictions still apply.
- `function.row_security_active` (Rejected) SQL capability 'function.row_security_active' is unavailable for MySQL.
- `function.rowidtochar` (Rejected) SQL capability 'function.rowidtochar' is unavailable for MySQL.
- `function.rowidtonchar` (Rejected) SQL capability 'function.rowidtonchar' is unavailable for MySQL.
- `function.rpad` (Supported) Native-only RPAD accepts 3 argument(s). Types and semantics follow the server.
- `function.rtrim` (Supported) Core models RTRIM as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.scale` (Rejected) SQL capability 'function.scale' is unavailable for MySQL.
- `function.sec_to_time` (Supported) Native-only SEC_TO_TIME accepts 1 argument(s). Types and semantics follow the server.
- `function.session_user` (Supported) Native-only SESSION_USER accepts 0 argument(s). Types and semantics follow the server.
- `function.set_bit` (Rejected) SQL capability 'function.set_bit' is unavailable for MySQL.
- `function.set_byte` (Rejected) SQL capability 'function.set_byte' is unavailable for MySQL.
- `function.set_masklen` (Rejected) SQL capability 'function.set_masklen' is unavailable for MySQL.
- `function.setweight` (Rejected) SQL capability 'function.setweight' is unavailable for MySQL.
- `function.sha` (Supported) Native-only SHA accepts 1 argument(s). Types and semantics follow the server.
- `function.sha1` (Supported) Native-only SHA1 accepts 1 argument(s). Types and semantics follow the server.
- `function.sha2` (Supported) Native-only SHA2 accepts 2 argument(s). Types and semantics follow the server.
- `function.sha224` (Rejected) SQL capability 'function.sha224' is unavailable for MySQL.
- `function.sha256` (Rejected) SQL capability 'function.sha256' is unavailable for MySQL.
- `function.sha384` (Rejected) SQL capability 'function.sha384' is unavailable for MySQL.
- `function.sha512` (Rejected) SQL capability 'function.sha512' is unavailable for MySQL.
- `function.shobj_description` (Rejected) SQL capability 'function.shobj_description' is unavailable for MySQL.
- `function.sign` (Supported) Native-only SIGN accepts 1 argument(s). Types and semantics follow the server.
- `function.similar_to_escape` (Rejected) SQL capability 'function.similar_to_escape' is unavailable for MySQL.
- `function.sin` (Supported) Core models SIN as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.sind` (Rejected) SQL capability 'function.sind' is unavailable for MySQL.
- `function.sinh` (Rejected) SQL capability 'function.sinh' is unavailable for MySQL.
- `function.skewness_pop` (Rejected) SQL capability 'function.skewness_pop' is unavailable for MySQL.
- `function.skewness_samp` (Rejected) SQL capability 'function.skewness_samp' is unavailable for MySQL.
- `function.slope` (Rejected) SQL capability 'function.slope' is unavailable for MySQL.
- `function.soundex` (Supported) Native-only SOUNDEX accepts 1 argument(s). Types and semantics follow the server.
- `function.space` (Supported) Native-only SPACE accepts 1 argument(s). Types and semantics follow the server.
- `function.split_part` (Rejected) SQL capability 'function.split_part' is unavailable for MySQL.
- `function.sqlite_compileoption_get` (Rejected) SQL capability 'function.sqlite_compileoption_get' is unavailable for MySQL.
- `function.sqlite_compileoption_used` (Rejected) SQL capability 'function.sqlite_compileoption_used' is unavailable for MySQL.
- `function.sqlite_source_id` (Rejected) SQL capability 'function.sqlite_source_id' is unavailable for MySQL.
- `function.sqlite_version` (Rejected) SQL capability 'function.sqlite_version' is unavailable for MySQL.
- `function.sqrt` (Supported) Core models SQRT as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.square` (Rejected) SQL capability 'function.square' is unavailable for MySQL.
- `function.st_area` (Supported) Native-only ST_AREA accepts 1 argument(s). Types and semantics follow the server.
- `function.st_asbinary` (Supported) Native-only ST_ASBINARY accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.st_asgeojson` (Supported) Native-only ST_ASGEOJSON accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.st_astext` (Supported) Native-only ST_ASTEXT accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.st_aswkb` (Supported) Native-only ST_ASWKB accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.st_aswkt` (Supported) Native-only ST_ASWKT accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.st_buffer` (Supported) Native-only ST_BUFFER accepts 2 to 5 argument(s). Types and semantics follow the server.
- `function.st_buffer_strategy` (Supported) Native-only ST_BUFFER_STRATEGY accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.st_centroid` (Supported) Native-only ST_CENTROID accepts 1 argument(s). Types and semantics follow the server.
- `function.st_collect` (Supported) Native-only ST_COLLECT accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.st_contains` (Supported) Native-only ST_CONTAINS accepts 2 argument(s). Types and semantics follow the server.
- `function.st_convexhull` (Supported) Native-only ST_CONVEXHULL accepts 1 argument(s). Types and semantics follow the server.
- `function.st_crosses` (Supported) Native-only ST_CROSSES accepts 2 argument(s). Types and semantics follow the server.
- `function.st_difference` (Supported) Native-only ST_DIFFERENCE accepts 2 argument(s). Types and semantics follow the server.
- `function.st_dimension` (Supported) Native-only ST_DIMENSION accepts 1 argument(s). Types and semantics follow the server.
- `function.st_disjoint` (Supported) Native-only ST_DISJOINT accepts 2 argument(s). Types and semantics follow the server.
- `function.st_distance` (Supported) Native-only ST_DISTANCE accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.st_distance_sphere` (Supported) Native-only ST_DISTANCE_SPHERE accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.st_endpoint` (Supported) Native-only ST_ENDPOINT accepts 1 argument(s). Types and semantics follow the server.
- `function.st_envelope` (Supported) Native-only ST_ENVELOPE accepts 1 argument(s). Types and semantics follow the server.
- `function.st_equals` (Supported) Native-only ST_EQUALS accepts 2 argument(s). Types and semantics follow the server.
- `function.st_exteriorring` (Supported) Native-only ST_EXTERIORRING accepts 1 argument(s). Types and semantics follow the server.
- `function.st_frechetdistance` (Supported) Native-only ST_FRECHETDISTANCE accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.st_geohash` (Supported) Native-only ST_GEOHASH accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.st_geomcollfromtext` (Supported) Native-only ST_GEOMCOLLFROMTEXT accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.st_geomcollfromtxt` (Supported) Native-only ST_GEOMCOLLFROMTXT accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.st_geomcollfromwkb` (Supported) Native-only ST_GEOMCOLLFROMWKB accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.st_geometrycollectionfromtext` (Supported) Native-only ST_GEOMETRYCOLLECTIONFROMTEXT accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.st_geometrycollectionfromwkb` (Supported) Native-only ST_GEOMETRYCOLLECTIONFROMWKB accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.st_geometryfromtext` (Supported) Native-only ST_GEOMETRYFROMTEXT accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.st_geometryfromwkb` (Supported) Native-only ST_GEOMETRYFROMWKB accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.st_geometryn` (Supported) Native-only ST_GEOMETRYN accepts 2 argument(s). Types and semantics follow the server.
- `function.st_geometrytype` (Supported) Native-only ST_GEOMETRYTYPE accepts 1 argument(s). Types and semantics follow the server.
- `function.st_geomfromgeojson` (Supported) Native-only ST_GEOMFROMGEOJSON accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.st_geomfromtext` (Supported) Native-only ST_GEOMFROMTEXT accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.st_geomfromwkb` (Supported) Native-only ST_GEOMFROMWKB accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.st_hausdorffdistance` (Supported) Native-only ST_HAUSDORFFDISTANCE accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.st_interiorringn` (Supported) Native-only ST_INTERIORRINGN accepts 2 argument(s). Types and semantics follow the server.
- `function.st_intersection` (Supported) Native-only ST_INTERSECTION accepts 2 argument(s). Types and semantics follow the server.
- `function.st_intersects` (Supported) Native-only ST_INTERSECTS accepts 2 argument(s). Types and semantics follow the server.
- `function.st_isclosed` (Supported) Native-only ST_ISCLOSED accepts 1 argument(s). Types and semantics follow the server.
- `function.st_isempty` (Supported) Native-only ST_ISEMPTY accepts 1 argument(s). Types and semantics follow the server.
- `function.st_issimple` (Supported) Native-only ST_ISSIMPLE accepts 1 argument(s). Types and semantics follow the server.
- `function.st_isvalid` (Supported) Native-only ST_ISVALID accepts 1 argument(s). Types and semantics follow the server.
- `function.st_latfromgeohash` (Supported) Native-only ST_LATFROMGEOHASH accepts 1 argument(s). Types and semantics follow the server.
- `function.st_latitude` (Supported) Native-only ST_LATITUDE accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.st_length` (Supported) Native-only ST_LENGTH accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.st_linefromtext` (Supported) Native-only ST_LINEFROMTEXT accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.st_linefromwkb` (Supported) Native-only ST_LINEFROMWKB accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.st_lineinterpolatepoint` (Supported) Native-only ST_LINEINTERPOLATEPOINT accepts 2 argument(s). Types and semantics follow the server.
- `function.st_lineinterpolatepoints` (Supported) Native-only ST_LINEINTERPOLATEPOINTS accepts 2 argument(s). Types and semantics follow the server.
- `function.st_linestringfromtext` (Supported) Native-only ST_LINESTRINGFROMTEXT accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.st_linestringfromwkb` (Supported) Native-only ST_LINESTRINGFROMWKB accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.st_longfromgeohash` (Supported) Native-only ST_LONGFROMGEOHASH accepts 1 argument(s). Types and semantics follow the server.
- `function.st_longitude` (Supported) Native-only ST_LONGITUDE accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.st_makeenvelope` (Supported) Native-only ST_MAKEENVELOPE accepts 2 argument(s). Types and semantics follow the server.
- `function.st_mlinefromtext` (Supported) Native-only ST_MLINEFROMTEXT accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.st_mlinefromwkb` (Supported) Native-only ST_MLINEFROMWKB accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.st_mpointfromtext` (Supported) Native-only ST_MPOINTFROMTEXT accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.st_mpointfromwkb` (Supported) Native-only ST_MPOINTFROMWKB accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.st_mpolyfromtext` (Supported) Native-only ST_MPOLYFROMTEXT accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.st_mpolyfromwkb` (Supported) Native-only ST_MPOLYFROMWKB accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.st_multilinestringfromtext` (Supported) Native-only ST_MULTILINESTRINGFROMTEXT accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.st_multilinestringfromwkb` (Supported) Native-only ST_MULTILINESTRINGFROMWKB accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.st_multipointfromtext` (Supported) Native-only ST_MULTIPOINTFROMTEXT accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.st_multipointfromwkb` (Supported) Native-only ST_MULTIPOINTFROMWKB accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.st_multipolygonfromtext` (Supported) Native-only ST_MULTIPOLYGONFROMTEXT accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.st_multipolygonfromwkb` (Supported) Native-only ST_MULTIPOLYGONFROMWKB accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.st_numgeometries` (Supported) Native-only ST_NUMGEOMETRIES accepts 1 argument(s). Types and semantics follow the server.
- `function.st_numinteriorring` (Supported) Native-only ST_NUMINTERIORRING accepts 1 argument(s). Types and semantics follow the server.
- `function.st_numinteriorrings` (Supported) Native-only ST_NUMINTERIORRINGS accepts 1 argument(s). Types and semantics follow the server.
- `function.st_numpoints` (Supported) Native-only ST_NUMPOINTS accepts 1 argument(s). Types and semantics follow the server.
- `function.st_overlaps` (Supported) Native-only ST_OVERLAPS accepts 2 argument(s). Types and semantics follow the server.
- `function.st_pointatdistance` (Supported) Native-only ST_POINTATDISTANCE accepts 2 argument(s). Types and semantics follow the server.
- `function.st_pointfromgeohash` (Supported) Native-only ST_POINTFROMGEOHASH accepts 2 argument(s). Types and semantics follow the server.
- `function.st_pointfromtext` (Supported) Native-only ST_POINTFROMTEXT accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.st_pointfromwkb` (Supported) Native-only ST_POINTFROMWKB accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.st_pointn` (Supported) Native-only ST_POINTN accepts 2 argument(s). Types and semantics follow the server.
- `function.st_polyfromtext` (Supported) Native-only ST_POLYFROMTEXT accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.st_polyfromwkb` (Supported) Native-only ST_POLYFROMWKB accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.st_polygonfromtext` (Supported) Native-only ST_POLYGONFROMTEXT accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.st_polygonfromwkb` (Supported) Native-only ST_POLYGONFROMWKB accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.st_simplify` (Supported) Native-only ST_SIMPLIFY accepts 2 argument(s). Types and semantics follow the server.
- `function.st_srid` (Supported) Native-only ST_SRID accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.st_startpoint` (Supported) Native-only ST_STARTPOINT accepts 1 argument(s). Types and semantics follow the server.
- `function.st_swapxy` (Supported) Native-only ST_SWAPXY accepts 1 argument(s). Types and semantics follow the server.
- `function.st_symdifference` (Supported) Native-only ST_SYMDIFFERENCE accepts 2 argument(s). Types and semantics follow the server.
- `function.st_touches` (Supported) Native-only ST_TOUCHES accepts 2 argument(s). Types and semantics follow the server.
- `function.st_transform` (Supported) Native-only ST_TRANSFORM accepts 2 argument(s). Types and semantics follow the server.
- `function.st_union` (Supported) Native-only ST_UNION accepts 2 argument(s). Types and semantics follow the server.
- `function.st_validate` (Supported) Native-only ST_VALIDATE accepts 1 argument(s). Types and semantics follow the server.
- `function.st_within` (Supported) Native-only ST_WITHIN accepts 2 argument(s). Types and semantics follow the server.
- `function.st_x` (Supported) Native-only ST_X accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.st_y` (Supported) Native-only ST_Y accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.standard_hash` (Rejected) SQL capability 'function.standard_hash' is unavailable for MySQL.
- `function.starts_with` (Rejected) SQL capability 'function.starts_with' is unavailable for MySQL.
- `function.statement_digest` (Rejected) SQL capability 'function.statement_digest' requires MySQL 8.0.4+.
- `function.statement_digest_text` (Rejected) SQL capability 'function.statement_digest_text' requires MySQL 8.0.4+.
- `function.statement_timestamp` (Rejected) SQL capability 'function.statement_timestamp' is unavailable for MySQL.
- `function.stats_mode` (Rejected) SQL capability 'function.stats_mode' is unavailable for MySQL.
- `function.std` (Supported) Native-only STD accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.stddev` (Supported) Native-only STDDEV accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.stddev_pop` (Supported) Native-only STDDEV_POP accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.stddev_samp` (Supported) Native-only STDDEV_SAMP accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.stdev` (Rejected) SQL capability 'function.stdev' is unavailable for MySQL.
- `function.stdevp` (Rejected) SQL capability 'function.stdevp' is unavailable for MySQL.
- `function.str_to_date` (Supported) Native-only STR_TO_DATE accepts 2 argument(s). Types and semantics follow the server.
- `function.strcmp` (Supported) Native-only STRCMP accepts 2 argument(s). Types and semantics follow the server.
- `function.strftime` (Rejected) SQL capability 'function.strftime' is unavailable for MySQL.
- `function.string_escape` (Rejected) SQL capability 'function.string_escape' is unavailable for MySQL.
- `function.string_to_array` (Rejected) SQL capability 'function.string_to_array' is unavailable for MySQL.
- `function.strip` (Rejected) SQL capability 'function.strip' is unavailable for MySQL.
- `function.stuff` (Rejected) SQL capability 'function.stuff' is unavailable for MySQL.
- `function.subdate` (Supported) Native-only SUBDATE accepts 2 argument(s). Types and semantics follow the server.
- `function.substr` (Supported) Native-only SUBSTR accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.substr2` (Rejected) SQL capability 'function.substr2' is unavailable for MySQL.
- `function.substr4` (Rejected) SQL capability 'function.substr4' is unavailable for MySQL.
- `function.substrb` (Rejected) SQL capability 'function.substrb' is unavailable for MySQL.
- `function.substrc` (Rejected) SQL capability 'function.substrc' is unavailable for MySQL.
- `function.substring` (Supported) Native-only SUBSTRING accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.substring_index` (Supported) Native-only SUBSTRING_INDEX accepts 3 argument(s). Types and semantics follow the server.
- `function.subtime` (Supported) Native-only SUBTIME accepts 2 argument(s). Types and semantics follow the server.
- `function.subtype` (Rejected) SQL capability 'function.subtype' is unavailable for MySQL.
- `function.sum` (Supported) Core models SUM as a Aggregate function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.sys_context` (Rejected) SQL capability 'function.sys_context' is unavailable for MySQL.
- `function.sys_extract_utc` (Rejected) SQL capability 'function.sys_extract_utc' is unavailable for MySQL.
- `function.sys_guid` (Rejected) SQL capability 'function.sys_guid' is unavailable for MySQL.
- `function.sysdate` (Supported) MySQL SYSDATE() uses the native clock without a precision argument.
- `function.system_user` (Supported) Native-only SYSTEM_USER accepts 0 argument(s). Types and semantics follow the server.
- `function.tan` (Supported) Core models TAN as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.tand` (Rejected) SQL capability 'function.tand' is unavailable for MySQL.
- `function.tanh` (Rejected) SQL capability 'function.tanh' is unavailable for MySQL.
- `function.text` (Rejected) SQL capability 'function.text' is unavailable for MySQL.
- `function.text_larger` (Rejected) SQL capability 'function.text_larger' is unavailable for MySQL.
- `function.text_smaller` (Rejected) SQL capability 'function.text_smaller' is unavailable for MySQL.
- `function.textlen` (Rejected) SQL capability 'function.textlen' is unavailable for MySQL.
- `function.time` (Rejected) SQL capability 'function.time' is unavailable for MySQL.
- `function.time_format` (Supported) Native-only TIME_FORMAT accepts 2 argument(s). Types and semantics follow the server.
- `function.time_larger` (Rejected) SQL capability 'function.time_larger' is unavailable for MySQL.
- `function.time_smaller` (Rejected) SQL capability 'function.time_smaller' is unavailable for MySQL.
- `function.time_to_sec` (Supported) Native-only TIME_TO_SEC accepts 1 argument(s). Types and semantics follow the server.
- `function.timediff` (Supported) Native-only TIMEDIFF accepts 2 argument(s). Types and semantics follow the server.
- `function.timeofday` (Rejected) SQL capability 'function.timeofday' is unavailable for MySQL.
- `function.timestamp` (Rejected) SQL capability 'function.timestamp' is unavailable for MySQL.
- `function.timestamp_larger` (Rejected) SQL capability 'function.timestamp_larger' is unavailable for MySQL.
- `function.timestamp_smaller` (Rejected) SQL capability 'function.timestamp_smaller' is unavailable for MySQL.
- `function.timestamptz` (Rejected) SQL capability 'function.timestamptz' is unavailable for MySQL.
- `function.timestamptz_larger` (Rejected) SQL capability 'function.timestamptz_larger' is unavailable for MySQL.
- `function.timestamptz_smaller` (Rejected) SQL capability 'function.timestamptz_smaller' is unavailable for MySQL.
- `function.timetz_larger` (Rejected) SQL capability 'function.timetz_larger' is unavailable for MySQL.
- `function.timetz_smaller` (Rejected) SQL capability 'function.timetz_smaller' is unavailable for MySQL.
- `function.timezone` (Rejected) SQL capability 'function.timezone' is unavailable for MySQL.
- `function.to_ascii` (Rejected) SQL capability 'function.to_ascii' is unavailable for MySQL.
- `function.to_base64` (Supported) Native-only TO_BASE64 accepts 1 argument(s). Types and semantics follow the server.
- `function.to_bin` (Rejected) SQL capability 'function.to_bin' is unavailable for MySQL.
- `function.to_binary_double` (Rejected) SQL capability 'function.to_binary_double' is unavailable for MySQL.
- `function.to_binary_float` (Rejected) SQL capability 'function.to_binary_float' is unavailable for MySQL.
- `function.to_blob` (Rejected) SQL capability 'function.to_blob' is unavailable for MySQL.
- `function.to_boolean` (Rejected) SQL capability 'function.to_boolean' is unavailable for MySQL.
- `function.to_char` (Rejected) SQL capability 'function.to_char' is unavailable for MySQL.
- `function.to_clob` (Rejected) SQL capability 'function.to_clob' is unavailable for MySQL.
- `function.to_days` (Supported) Native-only TO_DAYS accepts 1 argument(s). Types and semantics follow the server.
- `function.to_dsinterval` (Rejected) SQL capability 'function.to_dsinterval' is unavailable for MySQL.
- `function.to_hex` (Rejected) SQL capability 'function.to_hex' is unavailable for MySQL.
- `function.to_json` (Rejected) SQL capability 'function.to_json' is unavailable for MySQL.
- `function.to_jsonb` (Rejected) SQL capability 'function.to_jsonb' is unavailable for MySQL.
- `function.to_multi_byte` (Rejected) SQL capability 'function.to_multi_byte' is unavailable for MySQL.
- `function.to_nchar` (Rejected) SQL capability 'function.to_nchar' is unavailable for MySQL.
- `function.to_nclob` (Rejected) SQL capability 'function.to_nclob' is unavailable for MySQL.
- `function.to_number` (Rejected) SQL capability 'function.to_number' is unavailable for MySQL.
- `function.to_oct` (Rejected) SQL capability 'function.to_oct' is unavailable for MySQL.
- `function.to_regclass` (Rejected) SQL capability 'function.to_regclass' is unavailable for MySQL.
- `function.to_regcollation` (Rejected) SQL capability 'function.to_regcollation' is unavailable for MySQL.
- `function.to_regnamespace` (Rejected) SQL capability 'function.to_regnamespace' is unavailable for MySQL.
- `function.to_regoper` (Rejected) SQL capability 'function.to_regoper' is unavailable for MySQL.
- `function.to_regoperator` (Rejected) SQL capability 'function.to_regoperator' is unavailable for MySQL.
- `function.to_regproc` (Rejected) SQL capability 'function.to_regproc' is unavailable for MySQL.
- `function.to_regprocedure` (Rejected) SQL capability 'function.to_regprocedure' is unavailable for MySQL.
- `function.to_regrole` (Rejected) SQL capability 'function.to_regrole' is unavailable for MySQL.
- `function.to_regtype` (Rejected) SQL capability 'function.to_regtype' is unavailable for MySQL.
- `function.to_regtypemod` (Rejected) SQL capability 'function.to_regtypemod' is unavailable for MySQL.
- `function.to_seconds` (Supported) Native-only TO_SECONDS accepts 1 argument(s). Types and semantics follow the server.
- `function.to_single_byte` (Rejected) SQL capability 'function.to_single_byte' is unavailable for MySQL.
- `function.to_timestamp` (Rejected) SQL capability 'function.to_timestamp' is unavailable for MySQL.
- `function.to_timestamp_tz` (Rejected) SQL capability 'function.to_timestamp_tz' is unavailable for MySQL.
- `function.to_tsquery` (Rejected) SQL capability 'function.to_tsquery' is unavailable for MySQL.
- `function.to_tsvector` (Rejected) SQL capability 'function.to_tsvector' is unavailable for MySQL.
- `function.to_utc_timestamp_tz` (Rejected) SQL capability 'function.to_utc_timestamp_tz' is unavailable for MySQL.
- `function.to_yminterval` (Rejected) SQL capability 'function.to_yminterval' is unavailable for MySQL.
- `function.total` (Rejected) SQL capability 'function.total' is unavailable for MySQL.
- `function.total_changes` (Rejected) SQL capability 'function.total_changes' is unavailable for MySQL.
- `function.totalorder` (Rejected) SQL capability 'function.totalorder' is unavailable for MySQL.
- `function.transaction_timestamp` (Rejected) SQL capability 'function.transaction_timestamp' is unavailable for MySQL.
- `function.translate` (Rejected) SQL capability 'function.translate' is unavailable for MySQL.
- `function.trim` (Supported) Core models TRIM as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.trim_array` (Rejected) SQL capability 'function.trim_array' is unavailable for MySQL.
- `function.trim_scale` (Rejected) SQL capability 'function.trim_scale' is unavailable for MySQL.
- `function.trunc` (Rejected) SQL capability 'function.trunc' is unavailable for MySQL.
- `function.ts_delete` (Rejected) SQL capability 'function.ts_delete' is unavailable for MySQL.
- `function.ts_headline` (Rejected) SQL capability 'function.ts_headline' is unavailable for MySQL.
- `function.ts_rank` (Rejected) SQL capability 'function.ts_rank' is unavailable for MySQL.
- `function.ts_rank_cd` (Rejected) SQL capability 'function.ts_rank_cd' is unavailable for MySQL.
- `function.tsmultirange` (Rejected) SQL capability 'function.tsmultirange' is unavailable for MySQL.
- `function.tsquery_phrase` (Rejected) SQL capability 'function.tsquery_phrase' is unavailable for MySQL.
- `function.tsrange` (Rejected) SQL capability 'function.tsrange' is unavailable for MySQL.
- `function.tsrange_subdiff` (Rejected) SQL capability 'function.tsrange_subdiff' is unavailable for MySQL.
- `function.tstzmultirange` (Rejected) SQL capability 'function.tstzmultirange' is unavailable for MySQL.
- `function.tstzrange` (Rejected) SQL capability 'function.tstzrange' is unavailable for MySQL.
- `function.tstzrange_subdiff` (Rejected) SQL capability 'function.tstzrange_subdiff' is unavailable for MySQL.
- `function.tsvector_to_array` (Rejected) SQL capability 'function.tsvector_to_array' is unavailable for MySQL.
- `function.txid_current_snapshot` (Rejected) SQL capability 'function.txid_current_snapshot' is unavailable for MySQL.
- `function.txid_snapshot_xmax` (Rejected) SQL capability 'function.txid_snapshot_xmax' is unavailable for MySQL.
- `function.txid_snapshot_xmin` (Rejected) SQL capability 'function.txid_snapshot_xmin' is unavailable for MySQL.
- `function.txid_visible_in_snapshot` (Rejected) SQL capability 'function.txid_visible_in_snapshot' is unavailable for MySQL.
- `function.typeof` (Rejected) SQL capability 'function.typeof' is unavailable for MySQL.
- `function.tz_offset` (Rejected) SQL capability 'function.tz_offset' is unavailable for MySQL.
- `function.ucase` (Supported) Native-only UCASE accepts 1 argument(s). Types and semantics follow the server.
- `function.uncompress` (Supported) Native-only UNCOMPRESS accepts 1 argument(s). Types and semantics follow the server.
- `function.uncompressed_length` (Supported) Native-only UNCOMPRESSED_LENGTH accepts 1 argument(s). Types and semantics follow the server.
- `function.unhex` (Supported) Native-only UNHEX accepts 1 argument(s). Types and semantics follow the server.
- `function.unicode` (Rejected) SQL capability 'function.unicode' is unavailable for MySQL.
- `function.unicode_assigned` (Rejected) SQL capability 'function.unicode_assigned' is unavailable for MySQL.
- `function.unicode_char` (Rejected) SQL capability 'function.unicode_char' is unavailable for MySQL.
- `function.unicode_val` (Rejected) SQL capability 'function.unicode_val' is unavailable for MySQL.
- `function.unicode_version` (Rejected) SQL capability 'function.unicode_version' is unavailable for MySQL.
- `function.unistr` (Rejected) SQL capability 'function.unistr' is unavailable for MySQL.
- `function.unistr_quote` (Rejected) SQL capability 'function.unistr_quote' is unavailable for MySQL.
- `function.unix_timestamp` (Supported) Native-only UNIX_TIMESTAMP accepts 1 argument(s). Types and semantics follow the server.
- `function.unixepoch` (Rejected) SQL capability 'function.unixepoch' is unavailable for MySQL.
- `function.unlikely` (Rejected) SQL capability 'function.unlikely' is unavailable for MySQL.
- `function.updatexml` (Supported) Native-only UPDATEXML accepts 3 argument(s). Types and semantics follow the server.
- `function.upper` (Supported) Core models UPPER as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.upper_inc` (Rejected) SQL capability 'function.upper_inc' is unavailable for MySQL.
- `function.upper_inf` (Rejected) SQL capability 'function.upper_inf' is unavailable for MySQL.
- `function.userenv` (Rejected) SQL capability 'function.userenv' is unavailable for MySQL.
- `function.uuid` (Supported) Native-only UUID accepts 0 argument(s). Types and semantics follow the server.
- `function.uuid_extract_timestamp` (Rejected) SQL capability 'function.uuid_extract_timestamp' is unavailable for MySQL.
- `function.uuid_extract_version` (Rejected) SQL capability 'function.uuid_extract_version' is unavailable for MySQL.
- `function.uuid_short` (Supported) Native-only UUID_SHORT accepts 0 argument(s). Types and semantics follow the server.
- `function.uuid_to_bin` (Supported) Native-only UUID_TO_BIN accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.uuid_to_char` (Rejected) SQL capability 'function.uuid_to_char' is unavailable for MySQL.
- `function.uuid_to_raw` (Rejected) SQL capability 'function.uuid_to_raw' is unavailable for MySQL.
- `function.validate_password_strength` (Supported) Native-only VALIDATE_PASSWORD_STRENGTH accepts 1 argument(s). Types and semantics follow the server.
- `function.var` (Rejected) SQL capability 'function.var' is unavailable for MySQL.
- `function.var_pop` (Supported) Native-only VAR_POP accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.var_samp` (Supported) Native-only VAR_SAMP accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.variance` (Supported) Native-only VARIANCE accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.varp` (Rejected) SQL capability 'function.varp' is unavailable for MySQL.
- `function.vector` (Rejected) SQL capability 'function.vector' is unavailable for MySQL.
- `function.vector_dimension_count` (Rejected) SQL capability 'function.vector_dimension_count' is unavailable for MySQL.
- `function.vector_dimension_format` (Rejected) SQL capability 'function.vector_dimension_format' is unavailable for MySQL.
- `function.vector_distance` (Rejected) SQL capability 'function.vector_distance' is unavailable for MySQL.
- `function.vector_norm` (Rejected) SQL capability 'function.vector_norm' is unavailable for MySQL.
- `function.vector_serialize` (Rejected) SQL capability 'function.vector_serialize' is unavailable for MySQL.
- `function.version` (Supported) Native-only VERSION accepts 0 argument(s). Types and semantics follow the server.
- `function.vsize` (Rejected) SQL capability 'function.vsize' is unavailable for MySQL.
- `function.websearch_to_tsquery` (Rejected) SQL capability 'function.websearch_to_tsquery' is unavailable for MySQL.
- `function.weekday` (Supported) Native-only WEEKDAY accepts 1 argument(s). Types and semantics follow the server.
- `function.weekofyear` (Supported) Native-only WEEKOFYEAR accepts 1 argument(s). Types and semantics follow the server.
- `function.width` (Rejected) SQL capability 'function.width' is unavailable for MySQL.
- `function.width_bucket` (Rejected) SQL capability 'function.width_bucket' is unavailable for MySQL.
- `function.xid` (Rejected) SQL capability 'function.xid' is unavailable for MySQL.
- `function.xid8_larger` (Rejected) SQL capability 'function.xid8_larger' is unavailable for MySQL.
- `function.xid8_smaller` (Rejected) SQL capability 'function.xid8_smaller' is unavailable for MySQL.
- `function.xml` (Rejected) SQL capability 'function.xml' is unavailable for MySQL.
- `function.xml_is_well_formed` (Rejected) SQL capability 'function.xml_is_well_formed' is unavailable for MySQL.
- `function.xml_is_well_formed_content` (Rejected) SQL capability 'function.xml_is_well_formed_content' is unavailable for MySQL.
- `function.xml_is_well_formed_document` (Rejected) SQL capability 'function.xml_is_well_formed_document' is unavailable for MySQL.
- `function.xmlagg` (Rejected) SQL capability 'function.xmlagg' is unavailable for MySQL.
- `function.xmlcdata` (Rejected) SQL capability 'function.xmlcdata' is unavailable for MySQL.
- `function.xmlcomment` (Rejected) SQL capability 'function.xmlcomment' is unavailable for MySQL.
- `function.xmlconcat` (Rejected) SQL capability 'function.xmlconcat' is unavailable for MySQL.
- `function.xmltext` (Rejected) SQL capability 'function.xmltext' is unavailable for MySQL.
- `function.xpath` (Rejected) SQL capability 'function.xpath' is unavailable for MySQL.
- `function.xpath_exists` (Rejected) SQL capability 'function.xpath_exists' is unavailable for MySQL.
- `function.yearweek` (Supported) Native-only YEARWEEK accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.zeroblob` (Rejected) SQL capability 'function.zeroblob' is unavailable for MySQL.
- `join.full` (Rejected) FULL JOIN follows provider capability rules.
- `join.natural` (Translated) NATURAL JOIN implicit common-column semantics are preserved natively; Core does not invent or expand the schema-dependent predicate.
- `join.right` (Translated) RIGHT JOIN follows provider capability rules.
- `join.using` (Translated) Named-column JOIN ... USING is represented explicitly in the Core AST and emitted natively for PostgreSQL, MySQL, SQLite, Oracle, and Firebird.
- `json.extract` (Translated) Portable JSON extraction is provider-gated.
- `json.operator.mysql_arrow` (Rejected) MySQL source -> is accepted only with an explicit ServerVersion 5.7.9+ source profile, a JSON column identifier on the left, and a literal JSON path on the right; it canonicalizes to JSON_EXTRACT. The separate ->> text-result capability requires MySQL 5.7.13+.
- `json.operator.mysql_unquoted_arrow` (Rejected) MySQL 5.7.13+ source and target profiles preserve native JSON_UNQUOTE(JSON_EXTRACT(column, constant path)) text semantics; cross-provider lowering remains rejected.
- `json.operator.postgres_arrow` (Rejected) PostgreSQL JSON -> / ->> are provider-native typed operators and remain fail-closed for cross-provider targets.
- `json.path.array_index_extract` (Translated) Constant non-negative array indexes in JSON extraction paths are represented as typed path segments and lower to PostgreSQL JSONB_EXTRACT_PATH or native JSON_EXTRACT.
- `json.path.simple` (Translated) Portable JSON paths require constant paths beginning at $. Simple property chains remain portable wherever the enclosing JSON operation is supported.
- `json.set` (Translated) Portable JSON mutation is provider-gated. Array-index mutation remains fail-closed because missing/out-of-range update semantics differ across providers.
- `numeric.decimal_extended` (Translated) Extended exact decimal values use the provider exact-numeric contract.
- `operator.ilike` (Rejected) Core preserves PostgreSQL ILIKE only for PostgreSQL targets.
- `operator.is_distinct_from` (Translated) Canonical IS NOT DISTINCT FROM lowers to MySQL <=>; IS DISTINCT FROM lowers to NOT (<=>), preserving two-valued NULL-safe comparison semantics.
- `ordering.nulls` (Translated) Structured ASC NULLS FIRST and DESC NULLS LAST are canonicalized to the provider's identical native default ordering and the unsupported modifier is omitted. ASC NULLS LAST and DESC NULLS FIRST are translated with a CASE null-rank only when ORDER BY is a direct row-source column, including window ordering and nested DML SELECTs. DISTINCT statement tails, set-operation tails, projection alias references, and computed expressions remain fail-closed so Core does not duplicate arbitrary expression evaluation or violate provider ORDER BY select-list rules. Raw MySQL/SQL Server source syntax with NULLS modifiers is rejected at the source-dialect boundary.
- `ordering.ordinal` (Translated) Statement ORDER BY output positions are typed ordinals.
- `parameter.unbound` (Rejected) Unbound SQL parameters are rejected.
- `provider.source_profile` (Supported) Raw SQL compilation accepts a separate optional source runtime profile for session-dependent and version-dependent source semantics. The source profile provider must match the parsed source dialect and never authorizes target capabilities. MySQL source || is resolved as concatenation only when PIPES_AS_CONCAT or ANSI is explicitly declared; MySQL double-quoted identifiers are accepted only when ANSI_QUOTES or ANSI is explicitly declared. MySQL backslash-containing single-quoted strings and quoted identifiers use ordinary-character semantics only when NO_BACKSLASH_ESCAPES is explicitly declared; ANSI does not imply NO_BACKSLASH_ESCAPES. Under NO_BACKSLASH_ESCAPES, raw MySQL LIKE is accepted only when the source declares an explicit single-character ESCAPE clause; omitting that contract remains fail-closed rather than guessing pattern escape semantics. Raw SQL Server || source spelling remains fail-closed, including SQL Server 2025, until the Core source parser has an explicit T-SQL 17.x precedence/grammar contract. Raw SQLite RIGHT/FULL OUTER JOIN requires source ServerVersion 3.39+, raw SQLite ON CONFLICT UPSERT requires source ServerVersion 3.24+, raw SQLite RETURNING requires source ServerVersion 3.35+, and portable multi-row Firebird DSQL RETURNING requires source ServerVersion 5.0+. Absent or unrelated modes and versions remain fail-closed rather than guessing runtime semantics.
- `provider.target_profile` (Supported) Core accepts optional target runtime metadata including server version, compatibility level, session modes, and session settings. Undeclared target-profile-dependent capabilities remain fail-closed; SQL Server REGEXP_LIKE is enabled only by a declared target profile at compatibility level 170+, SQL Server canonical string concatenation requires runtime proof (ServerVersion 17.x with compatibility level 170+ emits native ||; ServerVersion 14.x+ or an explicit CONCAT_NULL_YIELDS_NULL=ON contract uses +), SQLite RIGHT/FULL OUTER JOIN requires ServerVersion 3.39+, SQLite deterministic ON CONFLICT UPSERT requires ServerVersion 3.24+, SQLite DML RETURNING requires ServerVersion 3.35+, portable multi-row Firebird DSQL RETURNING requires ServerVersion 5.0+, and conditional MySQL assured ON DUPLICATE KEY UPDATE lowering requires ServerVersion 8.0.19+ so Core can use proposed-row aliases instead of deprecated VALUES(column).
- `provider.unique_key_metadata` (Supported) Provider metadata readers inventory PRIMARY and UNIQUE conflict sources across PostgreSQL, MySQL, SQLite, SQL Server, Oracle, and Firebird. Simple enforced full-column keys are distinguishable from partial, expression/computed, prefix, disabled/invalid, or otherwise richer key shapes, and richer enforced keys remain visible instead of being filtered out. This metadata is an assurance prerequisite only; it does not by itself authorize a SQL lowering.
- `regex.match` (Translated) REGEXP_LIKE semantics are translated to provider-native regex syntax.
- `select.apply_join` (Rejected) SQL capability 'select.apply_join' has no proven native syntax for MySQL.
- `select.basic` (Translated) SELECT/WHERE/GROUP BY/HAVING/ORDER BY and JOIN are represented structurally.
- `select.cte_definition_local` (Translated) A CTE body may declare its own local WITH scope. Core recursively validates and renders each nested scope directly from the canonical AST without hoisting local definitions. Same-name shadowing, positional binding order, and local set-operation bodies with outer ORDER BY/LIMIT/OFFSET are preserved; CTE definitions have no parent correlation scope in the Core binder.
- `select.cte_derived` (Translated) Derived-table-local CTEs preserve lexical scope.
- `select.cte_scalar_root` (Translated) Scalar and EXISTS root CTE set queries preserve correlated outer references, combined output name ordering, and output ordinal ordering.
- `select.cte_scope` (Rejected) For PostgreSQL, MySQL, and SQLite scalar/EXISTS root CTE set queries, Core preserves correlated outer scope for outer ORDER BY/LIMIT/OFFSET when ORDER BY references only combined output names or output ordinals. Richer set-result ORDER BY expressions remain fail-closed because removing the generated _set wrapper is not yet proven scope- and ordering-equivalent for those expressions. Provider-specific nested-WITH support is declared separately by select.cte_derived, select.cte_set_branch, select.cte_scalar_root, and select.cte_definition_local.
- `select.cte_set` (Translated) Root CTEs and set operations are represented structurally.
- `select.cte_set_branch` (Translated) Set-operation branch CTEs preserve lexical scope.
- `select.distinct_on` (Rejected) PostgreSQL first-row-per-group DISTINCT ON semantics have no proven cross-provider lowering and remain fail-closed.
- `select.fetch_percent` (Rejected) SQL capability 'select.fetch_percent' has no proven native or semantics-preserving lowering for MySQL.
- `select.fetch_with_ties` (Rejected) SQL capability 'select.fetch_with_ties' has no proven native or semantics-preserving lowering for MySQL.
- `select.lateral_derived` (Rejected) MySQL LATERAL derived-table correlation requires explicit target ServerVersion 8.0.14+; undeclared versions remain fail-closed.
- `select.pivot` (Rejected) PIVOT and UNPIVOT are native only to SQL Server and Oracle.
- `select.recursive_cte` (Rejected) WITH RECURSIVE requires an explicit target ServerVersion; minimum proven version is 8.0.1.
- `select.row_limit` (Translated) Structured Core row-count limits are translated to provider-native target syntax. Raw LIMIT spelling is accepted only for PostgreSQL, MySQL, and SQLite source dialects. PostgreSQL LIMIT ALL is canonicalized to no row-count limit, including LIMIT ALL OFFSET n where only the offset remains; MySQL and SQLite reject LIMIT ALL. MySQL and SQLite additionally accept native LIMIT offset,row_count and canonicalize the first integer to OFFSET and the second to LIMIT; PostgreSQL comma-form LIMIT is rejected. Raw bare OFFSET remains valid PostgreSQL syntax; MySQL and SQLite accept OFFSET only after LIMIT, and comma-form LIMIT cannot be combined with a separate OFFSET clause. PostgreSQL, Oracle, and Firebird raw source may use the modeled SQL-standard integer OFFSET ... ROW(S) and FETCH FIRST/NEXT ... ROW(S) ONLY forms, including FETCH without OFFSET; PostgreSQL may omit ROW/ROWS after OFFSET and may omit the FETCH count, which canonicalizes to one row. Explicit LIMIT and FETCH clauses remain mutually exclusive at the raw source boundary, including LIMIT ALL, matching PostgreSQL's alternative-syntax grammar. SQL Server raw OFFSET/FETCH requires statement-level ORDER BY, FETCH requires a preceding OFFSET, and TOP cannot share the same query scope. Oracle FETCH ... PERCENT is modeled separately by select.fetch_percent as a typed native percentage; percentage expressions beyond numeric literals and non-integer row-count expressions remain fail-closed. FETCH ... WITH TIES is modeled separately by select.fetch_with_ties because its result cardinality can exceed the FETCH count.
- `select.singleton` (Translated) SELECT without FROM preserves singleton-row semantics.
- `select.tablesample` (Rejected) TABLESAMPLE requires a MySQL 8.4+ profile with MYSQL_HEATWAVE=1 for the secondary engine.
- `select.unpivot` (Rejected) PIVOT and UNPIVOT are native only to SQL Server and Oracle.
- `set.except_all` (Rejected) MySQL 8.0.31+ EXCEPT ALL uses native duplicate-preserving syntax; source and target version profiles are independently validated. Cross-provider character collation and coercion equivalence is not asserted.
- `set.intersect_all` (Rejected) MySQL 8.0.31+ INTERSECT ALL uses native duplicate-preserving syntax; source and target version profiles are independently validated. Cross-provider character collation and coercion equivalence is not asserted.
- `temporal.current_keywords` (Supported) CURRENT_DATE/TIME/TIMESTAMP use provider translation where required.
- `temporal.date_arithmetic` (Translated) Date-add units DAY, WEEK, MONTH, QUARTER, YEAR, HOUR, MINUTE, and SECOND are typed in the closed F# AST. PostgreSQL, MySQL, SQL Server, and Firebird have declared lowering for all eight units. Oracle and SQLite currently admit DAY, WEEK, HOUR, MINUTE, and SECOND only; MONTH, QUARTER, and YEAR remain fail-closed because Oracle YEAR-TO-MONTH interval arithmetic can reject invalid rollover dates while SQLite defaults to ceiling rollover and its semantics-preserving floor modifier requires a separately proven SQLite 3.46+ target profile. Raw source grammar includes SQL Server/Firebird DATEADD, MySQL TIMESTAMPADD, SQL Server DATEPART, PostgreSQL DATE_PART, and the existing DATEDIFF families. Cross-provider non-DAY date difference remains fail-closed because provider boundary-counting semantics are not proven equivalent.
- `temporal.date_format` (Translated) Date formatting uses declared provider lowering.
- `temporal.date_only` (Supported) MySQL DATE(expr) is canonicalized explicitly and lowered back to native DATE(expr).
- `temporal.date_part.clock` (Supported) HOUR, MINUTE, and SECOND are represented canonically. PostgreSQL, MySQL, SQL Server, SQLite, and Firebird have declared target lowering; Firebird uses native EXTRACT with a TIME cast to preserve clock values up to native fractional-second precision. Oracle remains target-gated until operand temporal-type semantics are proven.
- `temporal.date_part.day_of_year` (Supported) PostgreSQL DOY is one-based (1..366); Firebird YEARDAY is zero-based (0..365). Firebird/PostgreSQL cross-targets use bounded SMALLINT +1/-1, while MySQL DAYOFYEAR, SQLite integer-cast STRFTIME('%j') and SQL Server DATEPART(DAYOFYEAR, CAST(value AS DATE)) preserve the source meaning (subtracting one for YEARDAY). Oracle uses TO_NUMBER(TO_CHAR(CAST(value AS DATE), 'DDD', 'NLS_CALENDAR=Gregorian')), subtracting one for YEARDAY. The date operand is emitted once; source grammar remains unchanged.
- `temporal.date_part.iso_week` (Supported) PostgreSQL and Firebird EXTRACT(WEEK), PostgreSQL DATE_PART('week', value), and SQL Server DATEPART(ISO_WEEK/ISOWK/ISOWW, value) use ISO-8601 Monday-first weeks 1..53. MySQL target emits WEEK(date,3), never session-default WEEK; SQLite derives the ordinal week number from the ISO week's Thursday via integer CAST and division, without SQLite 3.46+ %V. SQL Server target uses DATEPART(ISO_WEEK, CAST(value AS DATE)), independent of DATEFIRST for date-valued operands. Oracle target uses TO_NUMBER(TO_CHAR(CAST(value AS DATE), 'IW')) for date-valued operands. Session-dependent SQL Server DATEPART(WEEK/WK/WW), unproven WEEK source functions and other source EXTRACT(WEEK) spellings remain rejected.
- `temporal.date_part.iso_weekday` (Supported) PostgreSQL ISODOW counts Monday=1 through Sunday=7. MySQL WEEKDAY is Monday=0 and lowers with +1; SQLite STRFTIME('%w') is Sunday=0 and lowers with integer modulo +1; Firebird WEEKDAY is Sunday=0 and lowers with MOD(WEEKDAY+6,7)+1 as SMALLINT. SQL Server derives Monday-one numbering from DATEDIFF against 1900-01-01 using normalized modulo, independent of DATEFIRST. Oracle derives Monday-one numbering from Gregorian TRUNC and normalized MOD against DATE '1900-01-01'. Non-PostgreSQL ISODOW source syntax remains rejected.
- `temporal.date_part.iso_year` (Supported) PostgreSQL ISOYEAR is the ISO-8601 week-year, which can differ from calendar YEAR near New Year. MySQL uses YEARWEEK(date,3) DIV 100; SQLite derives the year from the week's Thursday with DATE(...,'-3 days','weekday 4') and casts STRFTIME('%Y') to integer without requiring SQLite 3.46. SQL Server 16.0+ with an explicit target profile derives the Thursday via DATEADD(day,3,DATETRUNC(iso_week,CAST(value AS DATE))); date-valued operands preserve ISO year independently of DATEFIRST. Firebird 5.0+ with an explicit target profile derives the Thursday via nonnegative day offsets from Monday 0001-01-01, integer division by seven, and DATEADD. Oracle uses EXTRACT(YEAR FROM (TRUNC(CAST(value AS DATE),'IW') + 3)) for date-valued operands independent of NLS_CALENDAR. These lowerings emit the date operand once. Missing or older SQL Server and Firebird profiles and non-PostgreSQL ISOYEAR source syntax remain rejected.
- `temporal.date_part.postgres_extended` (Rejected) PostgreSQL-native EXTRACT includes DOW, DOY, ISODOW, ISOYEAR, WEEK, EPOCH, CENTURY, DECADE, MILLENNIUM, JULIAN, MILLISECONDS, MICROSECONDS, TIMEZONE, TIMEZONE_HOUR, and TIMEZONE_MINUTE. Firebird has separately proven WEEK, DOW, ISODOW, DOY and versioned ISOYEAR mappings; MySQL/SQLite have separate WEEK, ISODOW and ISOYEAR target mappings; this aggregate stays rejected outside PostgreSQL because other extended fields have no proven lowering.
- `temporal.date_part.quarter` (Supported) QUARTER is represented canonically. PostgreSQL emits native EXTRACT; MySQL and SQL Server use native quarter/datepart semantics; SQLite derives it from the numeric month; Firebird derives it from EXTRACT(MONTH) with integer arithmetic and a SMALLINT cast (no Firebird 5 dependency). Oracle uses CEIL(EXTRACT(MONTH FROM CAST(value AS DATE)) / 3) for date-valued operands, independent of NLS_CALENDAR; Oracle source EXTRACT(QUARTER) remains rejected.
- `temporal.date_part.sunday_zero_weekday` (Supported) PostgreSQL DOW and Firebird native WEEKDAY number Sunday=0 through Saturday=6. MySQL DAYOFWEEK is Sunday=1 and lowers with -1; SQLite STRFTIME('%w') is Sunday=0 but needs an INTEGER cast. SQL Server derives Sunday-zero numbering from DATEDIFF against 1900-01-07 using normalized modulo. Oracle derives Sunday-zero numbering from Gregorian TRUNC and normalized MOD against DATE '1900-01-07'. MySQL/Oracle source EXTRACT(DOW ...) remains invalid.
- `temporal.formatted_parse` (Translated) Formatted parse uses declared provider lowering.
- `temporal.offset_timestamp` (Rejected) MySQL has no native timestamp type that preserves an input UTC offset.
- `temporal.standalone_time` (Translated) Standalone TIME follows provider type capability.
- `temporal.typed_literals` (Translated) Structured Core DATE, TIME, and TIMESTAMP values are represented as typed temporal values and bound as provider parameters. Raw typed-literal spelling is source-profiled before AST canonicalization: PostgreSQL accepts DATE, TIME, TIMESTAMP, TIMESTAMP WITH TIME ZONE, and TIMESTAMP WITHOUT TIME ZONE; TIME WITH TIME ZONE remains fail-closed because the Core scalar model has no offset-time representation. MySQL accepts the basic forms (DATE/TIME/TIMESTAMP) but not WITH/WITHOUT TIME ZONE qualifiers; SQLite rejects ANSI typed-literal spelling; Oracle accepts DATE and TIMESTAMP basic spelling but not standalone TIME or the Core TIMESTAMP WITH/WITHOUT TIME ZONE spelling; Firebird accepts basic DATE/TIME/TIMESTAMP spelling, with zone information carried inside the literal value rather than a WITH/WITHOUT TIME ZONE type qualifier; SQL Server rejects ANSI typed-literal spelling and uses string values with CAST/CONVERT instead.
- `transaction.savepoint` (Supported) Static savepoint analysis with provider-specific transaction boundaries. SQL Server uses SAVE TRANSACTION.
- `window.basic` (Translated) OVER with PARTITION BY and ORDER BY is represented structurally.
- `window.exclude` (Rejected) SQL capability 'window.exclude' has no proven frame-exclusion semantics for this provider.
- `window.frame` (Translated) ROWS/RANGE frames are represented structurally.
- `window.groups` (Rejected) SQL capability 'window.groups' has no proven native peer-frame semantics for this provider.
- `window.null_treatment` (Rejected) SQL capability 'window.null_treatment' is not proven for target provider MySQL.
- `window.null_treatment.first_last` (Rejected) SQL capability 'window.null_treatment' is not proven for target provider MySQL.
- `window.null_treatment.ignore` (Rejected) SQL capability 'window.null_treatment' is not proven for target provider MySQL.
- `window.range_offset` (Supported) Core permits numeric RANGE offsets except on SQL Server. Frame and ordering validation still apply.

## Oracle

- `aggregate.filtered_count` (Rejected) FILTER COUNT follows native expression.filter target capability and its provider/version proof.
- `aggregate.filtered_distinct_count` (Rejected) FILTER DISTINCT COUNT follows the native expression.filter capability and its explicit provider/version proof.
- `aggregate.string` (Translated) String aggregation lowers to provider-native syntax.
- `aggregate.string.dynamic_separator` (Rejected) Dynamic aggregate separators remain fail-closed.
- `aggregate.string.ordering` (Rejected) Oracle ordered LISTAGG remains fail-closed unless the target capability profile explicitly declares ServerVersion 11.2 or newer.
- `ddl.truncate_table` (Supported) Destructive same-provider TRUNCATE TABLE requires one qualified table and independent live validation.
- `dml.advanced` (Rejected) Portable column-only DML RETURNING is tracked separately by dml.returning_output, deterministic explicit-target INSERT conflict handling by dml.upsert_merge, and metadata-assured single-row SQL Server MERGE by dml.merge.single_row. general MERGE with multi-row/table/query sources, Oracle MERGE, cross-provider MERGE lowering, MySQL any-unique-key ON DUPLICATE KEY lowering without a sole-enforced-key equivalence proof, and conflict-update predicates/functions/subqueries remain outside the proven contract.
- `dml.basic` (Translated) INSERT VALUES, UPDATE, and DELETE use the structured DML path.
- `dml.conflict_do_nothing_any` (Rejected) Targetless ON CONFLICT DO NOTHING is available only for native PostgreSQL and version-proven SQLite; other providers remain fail-closed.
- `dml.delete.using` (Rejected) Oracle direct-join DELETE requires an explicit target capability profile with ServerVersion 26.0 or newer.
- `dml.insert_implicit_columns` (Supported) INSERT INTO table VALUES (...) and INSERT INTO table SELECT ... without an explicit target-column list are preserved only for same-provider native compilation. Core validates uniform implicit VALUES row width but does not guess target-table column order or source/target width for implicit INSERT ... SELECT, leaving the native provider to validate its own schema contract. Cross-provider translation and conflict handling without explicit target columns remain fail-closed.
- `dml.insert_select` (Translated) INSERT SELECT is supported for statically-known source width.
- `dml.insert_select.cte_scope` (Translated) Statement-root CTE INSERT SELECT placement is provider-aware.
- `dml.merge.single_row` (Rejected) Oracle MERGE has distinct source/action/version semantics and is not yet admitted by the canonical source grammar; it remains fail-closed.
- `dml.nested_cte_scope` (Rejected) Nested DML CTE scope remains fail-closed.
- `dml.returning.expression` (Rejected) Rich RETURNING expressions remain fail-closed for this target provider.
- `dml.returning_output` (Rejected) Oracle DML RETURNING requires RETURNING INTO host or bind variables, which are outside the Core result-row execution contract.
- `dml.target_alias` (Rejected) DML target aliases remain target-gated until an equivalent provider-specific mutation alias contract is declared.
- `dml.update.boolean_assignment` (Rejected) Boolean UPDATE assignment follows scalar-boolean capability.
- `dml.update.from` (Rejected) Oracle UPDATE ... FROM requires an explicit target capability profile with ServerVersion 26.0 or newer.
- `dml.update_expression` (Translated) UPDATE SET accepts structured scalar expressions.
- `dml.upsert_merge` (Rejected) Oracle requires MERGE-style source and match semantics, but the Oracle source/action grammar and corresponding target guarantees are not yet represented by the canonical MERGE contract, so it remains fail-closed.
- `expression.arithmetic` (Translated) Arithmetic operators are preserved structurally.
- `expression.boolean_literal_source` (Translated) Structured Core boolean values remain canonical. Raw SQL Server source rejects bare TRUE/FALSE before AST canonicalization because T-SQL bit constants use 0/1 and Core does not reinterpret those bare tokens as identifiers; quoted identifiers and numeric bit predicates remain available.
- `expression.boolean_select` (Rejected) Boolean projection follows provider scalar-boolean capability.
- `expression.cast` (Translated) Standard CAST input is parsed into the closed algebraic SqlType model before normalization. Source spelling is retained for same-provider rendering. Cross-provider lowering uses typed semantics. Provider-native types carry explicit source-provider identity and fail closed at TargetCapability when no equivalent target type is proven. Raw PostgreSQL :: cast spelling remains source-dialect gated and is accepted only when the declared source dialect is PostgreSQL.
- `expression.concat` (Supported) The provider-native || operator is emitted.
- `expression.filter` (Rejected) Aggregate FILTER remains fail-closed unless the Oracle target capability profile explicitly declares ServerVersion 26.0 or newer.
- `expression.interval` (Rejected) PostgreSQL-style INTERVAL 'literal' has no declared target equivalent for this provider. Raw SQL that parses into this Core interval-literal shape is also rejected when the declared source dialect is non-PostgreSQL; provider-native interval forms such as MySQL INTERVAL expr unit require a separate structured translation contract.
- `expression.like_escape` (Translated) Explicit single-character literal LIKE ESCAPE is represented structurally and emitted for all target providers while the pattern remains parameterized. Dynamic, empty, multi-character, and control-character escape specifications fail-closed. MySQL NO_BACKSLASH_ESCAPES source requires the explicit escape contract for raw LIKE; target rendering does not rely on provider-default escape semantics.
- `expression.modulo` (Translated) MOD(left, right) lowering preserves modulo semantics.
- `expression.unary_numeric` (Translated) Unary numeric +expr and -expr are represented structurally for non-literal operands across all providers; signed numeric literals preserve their existing literal representation. Unary plus is normalized as an identity operation and unary minus is emitted natively.
- `function.abbrev` (Rejected) SQL capability 'function.abbrev' is unavailable for Oracle.
- `function.abs` (Supported) Core models ABS as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.acos` (Supported) Core models ACOS as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.acosd` (Rejected) SQL capability 'function.acosd' is unavailable for Oracle.
- `function.acosh` (Rejected) SQL capability 'function.acosh' is unavailable for Oracle.
- `function.add_months` (Supported) Native-only ADD_MONTHS accepts 2 argument(s). Types and semantics follow the server.
- `function.adddate` (Rejected) SQL capability 'function.adddate' is unavailable for Oracle.
- `function.addtime` (Rejected) SQL capability 'function.addtime' is unavailable for Oracle.
- `function.aes_decrypt` (Rejected) SQL capability 'function.aes_decrypt' is unavailable for Oracle.
- `function.aes_encrypt` (Rejected) SQL capability 'function.aes_encrypt' is unavailable for Oracle.
- `function.age` (Rejected) SQL capability 'function.age' is unavailable for Oracle.
- `function.any_value` (Supported) Native-only ANY_VALUE accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.approx_count_distinct` (Supported) Native-only APPROX_COUNT_DISTINCT accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.approx_median` (Supported) Native-only APPROX_MEDIAN accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.area` (Rejected) SQL capability 'function.area' is unavailable for Oracle.
- `function.array_agg` (Rejected) SQL capability 'function.array_agg' is unavailable for Oracle.
- `function.array_append` (Rejected) SQL capability 'function.array_append' is unavailable for Oracle.
- `function.array_cat` (Rejected) SQL capability 'function.array_cat' is unavailable for Oracle.
- `function.array_dims` (Rejected) SQL capability 'function.array_dims' is unavailable for Oracle.
- `function.array_fill` (Rejected) SQL capability 'function.array_fill' is unavailable for Oracle.
- `function.array_larger` (Rejected) SQL capability 'function.array_larger' is unavailable for Oracle.
- `function.array_length` (Rejected) SQL capability 'function.array_length' is unavailable for Oracle.
- `function.array_lower` (Rejected) SQL capability 'function.array_lower' is unavailable for Oracle.
- `function.array_ndims` (Rejected) SQL capability 'function.array_ndims' is unavailable for Oracle.
- `function.array_position` (Rejected) SQL capability 'function.array_position' is unavailable for Oracle.
- `function.array_positions` (Rejected) SQL capability 'function.array_positions' is unavailable for Oracle.
- `function.array_prepend` (Rejected) SQL capability 'function.array_prepend' is unavailable for Oracle.
- `function.array_remove` (Rejected) SQL capability 'function.array_remove' is unavailable for Oracle.
- `function.array_replace` (Rejected) SQL capability 'function.array_replace' is unavailable for Oracle.
- `function.array_sample` (Rejected) SQL capability 'function.array_sample' is unavailable for Oracle.
- `function.array_shuffle` (Rejected) SQL capability 'function.array_shuffle' is unavailable for Oracle.
- `function.array_smaller` (Rejected) SQL capability 'function.array_smaller' is unavailable for Oracle.
- `function.array_to_json` (Rejected) SQL capability 'function.array_to_json' is unavailable for Oracle.
- `function.array_to_string` (Rejected) SQL capability 'function.array_to_string' is unavailable for Oracle.
- `function.array_to_tsvector` (Rejected) SQL capability 'function.array_to_tsvector' is unavailable for Oracle.
- `function.array_upper` (Rejected) SQL capability 'function.array_upper' is unavailable for Oracle.
- `function.ascii` (Supported) Native-only ASCII accepts 1 argument(s). Types and semantics follow the server.
- `function.ascii_char` (Rejected) SQL capability 'function.ascii_char' is unavailable for Oracle.
- `function.ascii_val` (Rejected) SQL capability 'function.ascii_val' is unavailable for Oracle.
- `function.asciistr` (Supported) Native-only ASCIISTR accepts 1 argument(s). Types and semantics follow the server.
- `function.asin` (Supported) Core models ASIN as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.asind` (Rejected) SQL capability 'function.asind' is unavailable for Oracle.
- `function.asinh` (Rejected) SQL capability 'function.asinh' is unavailable for Oracle.
- `function.atan` (Supported) Core models ATAN as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.atan2` (Supported) Native-only ATAN2 accepts 2 argument(s). Types and semantics follow the server.
- `function.atan2d` (Rejected) SQL capability 'function.atan2d' is unavailable for Oracle.
- `function.atand` (Rejected) SQL capability 'function.atand' is unavailable for Oracle.
- `function.atanh` (Rejected) SQL capability 'function.atanh' is unavailable for Oracle.
- `function.atn2` (Rejected) SQL capability 'function.atn2' is unavailable for Oracle.
- `function.avg` (Supported) Core models AVG as a Aggregate function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.base64_decode` (Rejected) SQL capability 'function.base64_decode' is unavailable for Oracle.
- `function.base64_encode` (Rejected) SQL capability 'function.base64_encode' is unavailable for Oracle.
- `function.bin` (Rejected) SQL capability 'function.bin' is unavailable for Oracle.
- `function.bin_and` (Rejected) SQL capability 'function.bin_and' is unavailable for Oracle.
- `function.bin_not` (Rejected) SQL capability 'function.bin_not' is unavailable for Oracle.
- `function.bin_or` (Rejected) SQL capability 'function.bin_or' is unavailable for Oracle.
- `function.bin_shl` (Rejected) SQL capability 'function.bin_shl' is unavailable for Oracle.
- `function.bin_shl_rot` (Rejected) SQL capability 'function.bin_shl_rot' is unavailable for Oracle.
- `function.bin_shr` (Rejected) SQL capability 'function.bin_shr' is unavailable for Oracle.
- `function.bin_shr_rot` (Rejected) SQL capability 'function.bin_shr_rot' is unavailable for Oracle.
- `function.bin_to_num` (Supported) Native-only BIN_TO_NUM accepts 1 to 63 argument(s). Types and semantics follow the server.
- `function.bin_to_uuid` (Rejected) SQL capability 'function.bin_to_uuid' is unavailable for Oracle.
- `function.bin_xor` (Rejected) SQL capability 'function.bin_xor' is unavailable for Oracle.
- `function.bit` (Rejected) SQL capability 'function.bit' is unavailable for Oracle.
- `function.bit_and` (Rejected) SQL capability 'function.bit_and' is unavailable for Oracle.
- `function.bit_and_agg` (Supported) Native-only BIT_AND_AGG accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.bit_count` (Rejected) SQL capability 'function.bit_count' is unavailable for Oracle.
- `function.bit_length` (Rejected) SQL capability 'function.bit_length' is unavailable for Oracle.
- `function.bit_or` (Rejected) SQL capability 'function.bit_or' is unavailable for Oracle.
- `function.bit_or_agg` (Supported) Native-only BIT_OR_AGG accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.bit_xor` (Rejected) SQL capability 'function.bit_xor' is unavailable for Oracle.
- `function.bit_xor_agg` (Supported) Native-only BIT_XOR_AGG accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.bitand` (Supported) Native-only BITAND accepts 2 argument(s). Types and semantics follow the server.
- `function.bitmap_bit_position` (Supported) Native-only BITMAP_BIT_POSITION accepts 1 argument(s). Types and semantics follow the server.
- `function.bitmap_bucket_number` (Supported) Native-only BITMAP_BUCKET_NUMBER accepts 1 argument(s). Types and semantics follow the server.
- `function.bitor` (Supported) Native-only BITOR accepts 2 argument(s). Types and semantics follow the server.
- `function.bitxor` (Supported) Native-only BITXOR accepts 2 argument(s). Types and semantics follow the server.
- `function.blob_append` (Rejected) SQL capability 'function.blob_append' is unavailable for Oracle.
- `function.bool` (Rejected) SQL capability 'function.bool' is unavailable for Oracle.
- `function.bool_and` (Rejected) SQL capability 'function.bool_and' is unavailable for Oracle.
- `function.bool_or` (Rejected) SQL capability 'function.bool_or' is unavailable for Oracle.
- `function.bound_box` (Rejected) SQL capability 'function.bound_box' is unavailable for Oracle.
- `function.box` (Rejected) SQL capability 'function.box' is unavailable for Oracle.
- `function.bpchar_larger` (Rejected) SQL capability 'function.bpchar_larger' is unavailable for Oracle.
- `function.bpchar_smaller` (Rejected) SQL capability 'function.bpchar_smaller' is unavailable for Oracle.
- `function.broadcast` (Rejected) SQL capability 'function.broadcast' is unavailable for Oracle.
- `function.btrim` (Rejected) SQL capability 'function.btrim' is unavailable for Oracle.
- `function.cardinality` (Rejected) SQL capability 'function.cardinality' is unavailable for Oracle.
- `function.cashlarger` (Rejected) SQL capability 'function.cashlarger' is unavailable for Oracle.
- `function.cashsmaller` (Rejected) SQL capability 'function.cashsmaller' is unavailable for Oracle.
- `function.cbrt` (Rejected) SQL capability 'function.cbrt' is unavailable for Oracle.
- `function.center` (Rejected) SQL capability 'function.center' is unavailable for Oracle.
- `function.changes` (Rejected) SQL capability 'function.changes' is unavailable for Oracle.
- `function.char` (Rejected) SQL capability 'function.char' is unavailable for Oracle.
- `function.char_to_uuid` (Rejected) SQL capability 'function.char_to_uuid' is unavailable for Oracle.
- `function.chartorowid` (Supported) Native-only CHARTOROWID accepts 1 argument(s). Types and semantics follow the server.
- `function.chr` (Supported) Native-only CHR accepts 1 argument(s). Types and semantics follow the server.
- `function.cidr` (Rejected) SQL capability 'function.cidr' is unavailable for Oracle.
- `function.circle` (Rejected) SQL capability 'function.circle' is unavailable for Oracle.
- `function.clock_timestamp` (Rejected) SQL capability 'function.clock_timestamp' is unavailable for Oracle.
- `function.coalesce` (Supported) Core models COALESCE with at least two arguments. Type coercion follows the target.
- `function.coercibility` (Rejected) SQL capability 'function.coercibility' is unavailable for Oracle.
- `function.col_description` (Rejected) SQL capability 'function.col_description' is unavailable for Oracle.
- `function.collation` (Supported) Native-only COLLATION accepts 1 argument(s). Types and semantics follow the server.
- `function.compare_decfloat` (Rejected) SQL capability 'function.compare_decfloat' is unavailable for Oracle.
- `function.compose` (Supported) Native-only COMPOSE accepts 1 argument(s). Types and semantics follow the server.
- `function.compress` (Rejected) SQL capability 'function.compress' is unavailable for Oracle.
- `function.con_dbid_to_id` (Supported) Native-only CON_DBID_TO_ID accepts 1 argument(s). Types and semantics follow the server.
- `function.con_guid_to_id` (Supported) Native-only CON_GUID_TO_ID accepts 1 argument(s). Types and semantics follow the server.
- `function.con_id_to_con_name` (Supported) Native-only CON_ID_TO_CON_NAME accepts 1 argument(s). Types and semantics follow the server.
- `function.con_id_to_dbid` (Supported) Native-only CON_ID_TO_DBID accepts 1 argument(s). Types and semantics follow the server.
- `function.con_id_to_guid` (Supported) Native-only CON_ID_TO_GUID accepts 1 argument(s). Types and semantics follow the server.
- `function.con_id_to_uid` (Supported) Native-only CON_ID_TO_UID accepts 1 argument(s). Types and semantics follow the server.
- `function.con_name_to_id` (Supported) Native-only CON_NAME_TO_ID accepts 1 argument(s). Types and semantics follow the server.
- `function.con_uid_to_id` (Supported) Native-only CON_UID_TO_ID accepts 1 argument(s). Types and semantics follow the server.
- `function.concat` (Supported) Native-only CONCAT accepts 2 argument(s). Types and semantics follow the server.
- `function.concat_ws` (Rejected) SQL capability 'function.concat_ws' is unavailable for Oracle.
- `function.connection_id` (Rejected) SQL capability 'function.connection_id' is unavailable for Oracle.
- `function.conv` (Rejected) SQL capability 'function.conv' is unavailable for Oracle.
- `function.convert` (Supported) Native-only CONVERT accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.convert_from` (Rejected) SQL capability 'function.convert_from' is unavailable for Oracle.
- `function.convert_to` (Rejected) SQL capability 'function.convert_to' is unavailable for Oracle.
- `function.convert_tz` (Rejected) SQL capability 'function.convert_tz' is unavailable for Oracle.
- `function.corr` (Supported) Native-only CORR accepts 2 expression(s) without DISTINCT, FILTER or OVER.
- `function.cos` (Supported) Core models COS as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.cosd` (Rejected) SQL capability 'function.cosd' is unavailable for Oracle.
- `function.cosh` (Supported) Native-only COSH accepts 1 argument(s). Types and semantics follow the server.
- `function.cosine_distance` (Rejected) SQL capability 'function.cosine_distance' requires the tested Oracle 23.26+ profile.
- `function.cot` (Rejected) SQL capability 'function.cot' is unavailable for Oracle.
- `function.cotd` (Rejected) SQL capability 'function.cotd' is unavailable for Oracle.
- `function.count` (Supported) Core models COUNT as a Aggregate function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.covar_pop` (Supported) Native-only COVAR_POP accepts 2 expression(s) without DISTINCT, FILTER or OVER.
- `function.covar_samp` (Supported) Native-only COVAR_SAMP accepts 2 expression(s) without DISTINCT, FILTER or OVER.
- `function.crc32` (Rejected) SQL capability 'function.crc32' is unavailable for Oracle.
- `function.crypt_hash` (Rejected) SQL capability 'function.crypt_hash' is unavailable for Oracle.
- `function.cume_dist` (Supported) Core models CUME_DIST as a Window function with 0 to 0 arguments. Argument, window and provider restrictions still apply.
- `function.curdate` (Rejected) SQL capability 'function.curdate' is unavailable for Oracle.
- `function.current_database` (Rejected) SQL capability 'function.current_database' is unavailable for Oracle.
- `function.current_role` (Rejected) SQL capability 'function.current_role' is unavailable for Oracle.
- `function.current_schema` (Rejected) SQL capability 'function.current_schema' is unavailable for Oracle.
- `function.current_schemas` (Rejected) SQL capability 'function.current_schemas' is unavailable for Oracle.
- `function.curtime` (Rejected) SQL capability 'function.curtime' is unavailable for Oracle.
- `function.datalength` (Rejected) SQL capability 'function.datalength' is unavailable for Oracle.
- `function.date_add` (Rejected) SQL capability 'function.date_add' is unavailable for Oracle.
- `function.date_bin` (Rejected) SQL capability 'function.date_bin' is unavailable for Oracle.
- `function.date_larger` (Rejected) SQL capability 'function.date_larger' is unavailable for Oracle.
- `function.date_smaller` (Rejected) SQL capability 'function.date_smaller' is unavailable for Oracle.
- `function.date_subtract` (Rejected) SQL capability 'function.date_subtract' is unavailable for Oracle.
- `function.date_trunc` (Rejected) SQL capability 'function.date_trunc' is unavailable for Oracle.
- `function.datemultirange` (Rejected) SQL capability 'function.datemultirange' is unavailable for Oracle.
- `function.daterange` (Rejected) SQL capability 'function.daterange' is unavailable for Oracle.
- `function.daterange_canonical` (Rejected) SQL capability 'function.daterange_canonical' is unavailable for Oracle.
- `function.daterange_subdiff` (Rejected) SQL capability 'function.daterange_subdiff' is unavailable for Oracle.
- `function.datetime` (Rejected) SQL capability 'function.datetime' is unavailable for Oracle.
- `function.dayname` (Rejected) SQL capability 'function.dayname' is unavailable for Oracle.
- `function.dayofmonth` (Rejected) SQL capability 'function.dayofmonth' is unavailable for Oracle.
- `function.dayofweek` (Rejected) SQL capability 'function.dayofweek' is unavailable for Oracle.
- `function.dayofyear` (Rejected) SQL capability 'function.dayofyear' is unavailable for Oracle.
- `function.decode` (Supported) Native-only DECODE accepts 3 to 255 argument(s). Types and semantics follow the server.
- `function.decompose` (Supported) Native-only DECOMPOSE accepts 1 argument(s). Types and semantics follow the server.
- `function.degrees` (Rejected) SQL capability 'function.degrees' is unavailable for Oracle.
- `function.dense_rank` (Supported) Core models DENSE_RANK as a Window function with 0 to 0 arguments. Argument, window and provider restrictions still apply.
- `function.dexp` (Rejected) SQL capability 'function.dexp' is unavailable for Oracle.
- `function.diagonal` (Rejected) SQL capability 'function.diagonal' is unavailable for Oracle.
- `function.diameter` (Rejected) SQL capability 'function.diameter' is unavailable for Oracle.
- `function.difference` (Rejected) SQL capability 'function.difference' is unavailable for Oracle.
- `function.div` (Rejected) SQL capability 'function.div' is unavailable for Oracle.
- `function.dlog1` (Rejected) SQL capability 'function.dlog1' is unavailable for Oracle.
- `function.dlog10` (Rejected) SQL capability 'function.dlog10' is unavailable for Oracle.
- `function.dround` (Rejected) SQL capability 'function.dround' is unavailable for Oracle.
- `function.dtrunc` (Rejected) SQL capability 'function.dtrunc' is unavailable for Oracle.
- `function.dump` (Supported) Native-only DUMP accepts 1 to 4 argument(s). Types and semantics follow the server.
- `function.elt` (Rejected) SQL capability 'function.elt' is unavailable for Oracle.
- `function.empty_blob` (Supported) Native-only EMPTY_BLOB accepts 0 argument(s). Types and semantics follow the server.
- `function.empty_clob` (Supported) Native-only EMPTY_CLOB accepts 0 argument(s). Types and semantics follow the server.
- `function.encode` (Rejected) SQL capability 'function.encode' is unavailable for Oracle.
- `function.erf` (Rejected) SQL capability 'function.erf' is unavailable for Oracle.
- `function.erfc` (Rejected) SQL capability 'function.erfc' is unavailable for Oracle.
- `function.every` (Rejected) SQL capability 'function.every' is unavailable for Oracle.
- `function.exp` (Supported) Core models EXP as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.export_set` (Rejected) SQL capability 'function.export_set' is unavailable for Oracle.
- `function.extractvalue` (Rejected) SQL capability 'function.extractvalue' is unavailable for Oracle.
- `function.factorial` (Rejected) SQL capability 'function.factorial' is unavailable for Oracle.
- `function.family` (Rejected) SQL capability 'function.family' is unavailable for Oracle.
- `function.field` (Rejected) SQL capability 'function.field' is unavailable for Oracle.
- `function.find_in_set` (Rejected) SQL capability 'function.find_in_set' is unavailable for Oracle.
- `function.first_day` (Rejected) SQL capability 'function.first_day' is unavailable for Oracle.
- `function.first_value` (Supported) Core models FIRST_VALUE as a Window function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.float4` (Rejected) SQL capability 'function.float4' is unavailable for Oracle.
- `function.float4larger` (Rejected) SQL capability 'function.float4larger' is unavailable for Oracle.
- `function.float4smaller` (Rejected) SQL capability 'function.float4smaller' is unavailable for Oracle.
- `function.float8` (Rejected) SQL capability 'function.float8' is unavailable for Oracle.
- `function.float8larger` (Rejected) SQL capability 'function.float8larger' is unavailable for Oracle.
- `function.float8smaller` (Rejected) SQL capability 'function.float8smaller' is unavailable for Oracle.
- `function.floor` (Supported) Core models FLOOR as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.format_bytes` (Rejected) SQL capability 'function.format_bytes' is unavailable for Oracle.
- `function.format_pico_time` (Rejected) SQL capability 'function.format_pico_time' is unavailable for Oracle.
- `function.format_type` (Rejected) SQL capability 'function.format_type' is unavailable for Oracle.
- `function.found_rows` (Rejected) SQL capability 'function.found_rows' is unavailable for Oracle.
- `function.from_base64` (Rejected) SQL capability 'function.from_base64' is unavailable for Oracle.
- `function.from_days` (Rejected) SQL capability 'function.from_days' is unavailable for Oracle.
- `function.from_tz` (Supported) Native-only FROM_TZ accepts 2 argument(s). Types and semantics follow the server.
- `function.from_unixtime` (Rejected) SQL capability 'function.from_unixtime' is unavailable for Oracle.
- `function.gcd` (Rejected) SQL capability 'function.gcd' is unavailable for Oracle.
- `function.gen_random_uuid` (Rejected) SQL capability 'function.gen_random_uuid' is unavailable for Oracle.
- `function.gen_uuid` (Rejected) SQL capability 'function.gen_uuid' is unavailable for Oracle.
- `function.get_bit` (Rejected) SQL capability 'function.get_bit' is unavailable for Oracle.
- `function.get_byte` (Rejected) SQL capability 'function.get_byte' is unavailable for Oracle.
- `function.get_current_ts_config` (Rejected) SQL capability 'function.get_current_ts_config' is unavailable for Oracle.
- `function.getdatabaseencoding` (Rejected) SQL capability 'function.getdatabaseencoding' is unavailable for Oracle.
- `function.glob` (Rejected) SQL capability 'function.glob' is unavailable for Oracle.
- `function.greatest` (Supported) Native-only GREATEST accepts at least 1 argument(s). Types and semantics follow the server.
- `function.group_id` (Supported) Native-only GROUP_ID accepts 0 argument(s). Types and semantics follow the server.
- `function.grouping` (Supported) Native-only GROUPING accepts 1 argument(s). Types and semantics follow the server.
- `function.grouping_id` (Supported) Native-only GROUPING_ID accepts 1 to 63 argument(s). Types and semantics follow the server.
- `function.gtid_subset` (Rejected) SQL capability 'function.gtid_subset' is unavailable for Oracle.
- `function.gtid_subtract` (Rejected) SQL capability 'function.gtid_subtract' is unavailable for Oracle.
- `function.has_any_column_privilege` (Rejected) SQL capability 'function.has_any_column_privilege' is unavailable for Oracle.
- `function.has_column_privilege` (Rejected) SQL capability 'function.has_column_privilege' is unavailable for Oracle.
- `function.has_database_privilege` (Rejected) SQL capability 'function.has_database_privilege' is unavailable for Oracle.
- `function.has_foreign_data_wrapper_privilege` (Rejected) SQL capability 'function.has_foreign_data_wrapper_privilege' is unavailable for Oracle.
- `function.has_function_privilege` (Rejected) SQL capability 'function.has_function_privilege' is unavailable for Oracle.
- `function.has_language_privilege` (Rejected) SQL capability 'function.has_language_privilege' is unavailable for Oracle.
- `function.has_parameter_privilege` (Rejected) SQL capability 'function.has_parameter_privilege' is unavailable for Oracle.
- `function.has_schema_privilege` (Rejected) SQL capability 'function.has_schema_privilege' is unavailable for Oracle.
- `function.has_sequence_privilege` (Rejected) SQL capability 'function.has_sequence_privilege' is unavailable for Oracle.
- `function.has_server_privilege` (Rejected) SQL capability 'function.has_server_privilege' is unavailable for Oracle.
- `function.has_table_privilege` (Rejected) SQL capability 'function.has_table_privilege' is unavailable for Oracle.
- `function.has_tablespace_privilege` (Rejected) SQL capability 'function.has_tablespace_privilege' is unavailable for Oracle.
- `function.has_type_privilege` (Rejected) SQL capability 'function.has_type_privilege' is unavailable for Oracle.
- `function.hash` (Rejected) SQL capability 'function.hash' is unavailable for Oracle.
- `function.height` (Rejected) SQL capability 'function.height' is unavailable for Oracle.
- `function.hex` (Rejected) SQL capability 'function.hex' is unavailable for Oracle.
- `function.hex_decode` (Rejected) SQL capability 'function.hex_decode' is unavailable for Oracle.
- `function.hex_encode` (Rejected) SQL capability 'function.hex_encode' is unavailable for Oracle.
- `function.hextoraw` (Supported) Native-only HEXTORAW accepts 1 argument(s). Types and semantics follow the server.
- `function.host` (Rejected) SQL capability 'function.host' is unavailable for Oracle.
- `function.hostmask` (Rejected) SQL capability 'function.hostmask' is unavailable for Oracle.
- `function.icu_version` (Rejected) SQL capability 'function.icu_version' is unavailable for Oracle.
- `function.if` (Rejected) SQL capability 'function.if' is unavailable for Oracle.
- `function.iif` (Rejected) SQL capability 'function.iif' is unavailable for Oracle.
- `function.inet6_aton` (Rejected) SQL capability 'function.inet6_aton' is unavailable for Oracle.
- `function.inet6_ntoa` (Rejected) SQL capability 'function.inet6_ntoa' is unavailable for Oracle.
- `function.inet_aton` (Rejected) SQL capability 'function.inet_aton' is unavailable for Oracle.
- `function.inet_merge` (Rejected) SQL capability 'function.inet_merge' is unavailable for Oracle.
- `function.inet_ntoa` (Rejected) SQL capability 'function.inet_ntoa' is unavailable for Oracle.
- `function.inet_same_family` (Rejected) SQL capability 'function.inet_same_family' is unavailable for Oracle.
- `function.initcap` (Supported) Native-only INITCAP accepts 1 argument(s). Types and semantics follow the server.
- `function.inner_product` (Rejected) SQL capability 'function.inner_product' requires the tested Oracle 23.26+ profile.
- `function.instr2` (Supported) Native-only INSTR2 accepts 2 to 4 argument(s). Types and semantics follow the server.
- `function.instr4` (Supported) Native-only INSTR4 accepts 2 to 4 argument(s). Types and semantics follow the server.
- `function.instrb` (Supported) Native-only INSTRB accepts 2 to 4 argument(s). Types and semantics follow the server.
- `function.instrc` (Supported) Native-only INSTRC accepts 2 to 4 argument(s). Types and semantics follow the server.
- `function.int2` (Rejected) SQL capability 'function.int2' is unavailable for Oracle.
- `function.int2larger` (Rejected) SQL capability 'function.int2larger' is unavailable for Oracle.
- `function.int2smaller` (Rejected) SQL capability 'function.int2smaller' is unavailable for Oracle.
- `function.int4` (Rejected) SQL capability 'function.int4' is unavailable for Oracle.
- `function.int4inc` (Rejected) SQL capability 'function.int4inc' is unavailable for Oracle.
- `function.int4larger` (Rejected) SQL capability 'function.int4larger' is unavailable for Oracle.
- `function.int4multirange` (Rejected) SQL capability 'function.int4multirange' is unavailable for Oracle.
- `function.int4range` (Rejected) SQL capability 'function.int4range' is unavailable for Oracle.
- `function.int4range_canonical` (Rejected) SQL capability 'function.int4range_canonical' is unavailable for Oracle.
- `function.int4range_subdiff` (Rejected) SQL capability 'function.int4range_subdiff' is unavailable for Oracle.
- `function.int4smaller` (Rejected) SQL capability 'function.int4smaller' is unavailable for Oracle.
- `function.int8` (Rejected) SQL capability 'function.int8' is unavailable for Oracle.
- `function.int8dec` (Rejected) SQL capability 'function.int8dec' is unavailable for Oracle.
- `function.int8inc` (Rejected) SQL capability 'function.int8inc' is unavailable for Oracle.
- `function.int8larger` (Rejected) SQL capability 'function.int8larger' is unavailable for Oracle.
- `function.int8multirange` (Rejected) SQL capability 'function.int8multirange' is unavailable for Oracle.
- `function.int8range` (Rejected) SQL capability 'function.int8range' is unavailable for Oracle.
- `function.int8range_canonical` (Rejected) SQL capability 'function.int8range_canonical' is unavailable for Oracle.
- `function.int8range_subdiff` (Rejected) SQL capability 'function.int8range_subdiff' is unavailable for Oracle.
- `function.int8smaller` (Rejected) SQL capability 'function.int8smaller' is unavailable for Oracle.
- `function.interval` (Rejected) SQL capability 'function.interval' is unavailable for Oracle.
- `function.interval_larger` (Rejected) SQL capability 'function.interval_larger' is unavailable for Oracle.
- `function.interval_smaller` (Rejected) SQL capability 'function.interval_smaller' is unavailable for Oracle.
- `function.is_free_lock` (Rejected) SQL capability 'function.is_free_lock' is unavailable for Oracle.
- `function.is_ipv4` (Rejected) SQL capability 'function.is_ipv4' is unavailable for Oracle.
- `function.is_ipv4_compat` (Rejected) SQL capability 'function.is_ipv4_compat' is unavailable for Oracle.
- `function.is_ipv4_mapped` (Rejected) SQL capability 'function.is_ipv4_mapped' is unavailable for Oracle.
- `function.is_ipv6` (Rejected) SQL capability 'function.is_ipv6' is unavailable for Oracle.
- `function.is_normalized` (Rejected) SQL capability 'function.is_normalized' is unavailable for Oracle.
- `function.is_used_lock` (Rejected) SQL capability 'function.is_used_lock' is unavailable for Oracle.
- `function.is_uuid` (Rejected) SQL capability 'function.is_uuid' requires the tested Oracle 23.26+ profile.
- `function.isclosed` (Rejected) SQL capability 'function.isclosed' is unavailable for Oracle.
- `function.isdate` (Rejected) SQL capability 'function.isdate' is unavailable for Oracle.
- `function.isempty` (Rejected) SQL capability 'function.isempty' is unavailable for Oracle.
- `function.isfinite` (Rejected) SQL capability 'function.isfinite' is unavailable for Oracle.
- `function.ishorizontal` (Rejected) SQL capability 'function.ishorizontal' is unavailable for Oracle.
- `function.isjson` (Rejected) SQL capability 'function.isjson' is unavailable for Oracle.
- `function.isnull` (Rejected) SQL capability 'function.isnull' is unavailable for Oracle.
- `function.isnumeric` (Rejected) SQL capability 'function.isnumeric' is unavailable for Oracle.
- `function.isopen` (Rejected) SQL capability 'function.isopen' is unavailable for Oracle.
- `function.isparallel` (Rejected) SQL capability 'function.isparallel' is unavailable for Oracle.
- `function.isperp` (Rejected) SQL capability 'function.isperp' is unavailable for Oracle.
- `function.isvertical` (Rejected) SQL capability 'function.isvertical' is unavailable for Oracle.
- `function.json` (Rejected) SQL capability 'function.json' requires the tested Oracle 23.26+ profile.
- `function.json_agg` (Rejected) SQL capability 'function.json_agg' is unavailable for Oracle.
- `function.json_agg_strict` (Rejected) SQL capability 'function.json_agg_strict' is unavailable for Oracle.
- `function.json_array` (Supported) Native-only JSON_ARRAY accepts 0 to 127 argument(s). Types and semantics follow the server.
- `function.json_array_append` (Rejected) SQL capability 'function.json_array_append' is unavailable for Oracle.
- `function.json_array_insert` (Rejected) SQL capability 'function.json_array_insert' is unavailable for Oracle.
- `function.json_array_length` (Rejected) SQL capability 'function.json_array_length' is unavailable for Oracle.
- `function.json_arrayagg` (Supported) Native-only JSON_ARRAYAGG accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.json_build_array` (Rejected) SQL capability 'function.json_build_array' is unavailable for Oracle.
- `function.json_build_object` (Rejected) SQL capability 'function.json_build_object' is unavailable for Oracle.
- `function.json_contains` (Rejected) SQL capability 'function.json_contains' is unavailable for Oracle.
- `function.json_contains_path` (Rejected) SQL capability 'function.json_contains_path' is unavailable for Oracle.
- `function.json_depth` (Rejected) SQL capability 'function.json_depth' is unavailable for Oracle.
- `function.json_equal` (Supported) Native-only JSON_EQUAL accepts 2 argument(s). Types and semantics follow the server.
- `function.json_error_position` (Rejected) SQL capability 'function.json_error_position' is unavailable for Oracle.
- `function.json_extract_path` (Rejected) SQL capability 'function.json_extract_path' is unavailable for Oracle.
- `function.json_extract_path_text` (Rejected) SQL capability 'function.json_extract_path_text' is unavailable for Oracle.
- `function.json_group_array` (Rejected) SQL capability 'function.json_group_array' is unavailable for Oracle.
- `function.json_group_object` (Rejected) SQL capability 'function.json_group_object' is unavailable for Oracle.
- `function.json_insert` (Rejected) SQL capability 'function.json_insert' is unavailable for Oracle.
- `function.json_keys` (Rejected) SQL capability 'function.json_keys' is unavailable for Oracle.
- `function.json_length` (Rejected) SQL capability 'function.json_length' is unavailable for Oracle.
- `function.json_merge` (Rejected) SQL capability 'function.json_merge' is unavailable for Oracle.
- `function.json_merge_patch` (Rejected) SQL capability 'function.json_merge_patch' is unavailable for Oracle.
- `function.json_merge_preserve` (Rejected) SQL capability 'function.json_merge_preserve' is unavailable for Oracle.
- `function.json_mergepatch` (Supported) Native-only JSON_MERGEPATCH accepts 2 argument(s). Types and semantics follow the server.
- `function.json_modify` (Rejected) SQL capability 'function.json_modify' is unavailable for Oracle.
- `function.json_object` (Rejected) SQL capability 'function.json_object' is unavailable for Oracle.
- `function.json_object_agg` (Rejected) SQL capability 'function.json_object_agg' is unavailable for Oracle.
- `function.json_object_agg_strict` (Rejected) SQL capability 'function.json_object_agg_strict' is unavailable for Oracle.
- `function.json_object_agg_unique` (Rejected) SQL capability 'function.json_object_agg_unique' is unavailable for Oracle.
- `function.json_object_agg_unique_strict` (Rejected) SQL capability 'function.json_object_agg_unique_strict' is unavailable for Oracle.
- `function.json_objectagg` (Rejected) SQL capability 'function.json_objectagg' is unavailable for Oracle.
- `function.json_overlaps` (Rejected) SQL capability 'function.json_overlaps' is unavailable for Oracle.
- `function.json_patch` (Rejected) SQL capability 'function.json_patch' is unavailable for Oracle.
- `function.json_pretty` (Rejected) SQL capability 'function.json_pretty' is unavailable for Oracle.
- `function.json_query` (Rejected) SQL capability 'function.json_query' is unavailable for Oracle.
- `function.json_quote` (Rejected) SQL capability 'function.json_quote' is unavailable for Oracle.
- `function.json_remove` (Rejected) SQL capability 'function.json_remove' is unavailable for Oracle.
- `function.json_replace` (Rejected) SQL capability 'function.json_replace' is unavailable for Oracle.
- `function.json_scalar` (Rejected) SQL capability 'function.json_scalar' requires the tested Oracle 23.26+ profile.
- `function.json_schema_valid` (Rejected) SQL capability 'function.json_schema_valid' is unavailable for Oracle.
- `function.json_schema_validation_report` (Rejected) SQL capability 'function.json_schema_validation_report' is unavailable for Oracle.
- `function.json_search` (Rejected) SQL capability 'function.json_search' is unavailable for Oracle.
- `function.json_serialize` (Supported) Native-only JSON_SERIALIZE accepts 1 argument(s). Types and semantics follow the server.
- `function.json_storage_free` (Rejected) SQL capability 'function.json_storage_free' is unavailable for Oracle.
- `function.json_storage_size` (Rejected) SQL capability 'function.json_storage_size' is unavailable for Oracle.
- `function.json_strip_nulls` (Rejected) SQL capability 'function.json_strip_nulls' is unavailable for Oracle.
- `function.json_to_tsvector` (Rejected) SQL capability 'function.json_to_tsvector' is unavailable for Oracle.
- `function.json_type` (Rejected) SQL capability 'function.json_type' is unavailable for Oracle.
- `function.json_typeof` (Rejected) SQL capability 'function.json_typeof' is unavailable for Oracle.
- `function.json_unquote` (Rejected) SQL capability 'function.json_unquote' is unavailable for Oracle.
- `function.json_valid` (Rejected) SQL capability 'function.json_valid' is unavailable for Oracle.
- `function.json_value` (Rejected) SQL capability 'function.json_value' is unavailable for Oracle.
- `function.jsonb` (Rejected) SQL capability 'function.jsonb' is unavailable for Oracle.
- `function.jsonb_agg` (Rejected) SQL capability 'function.jsonb_agg' is unavailable for Oracle.
- `function.jsonb_agg_strict` (Rejected) SQL capability 'function.jsonb_agg_strict' is unavailable for Oracle.
- `function.jsonb_array` (Rejected) SQL capability 'function.jsonb_array' is unavailable for Oracle.
- `function.jsonb_array_length` (Rejected) SQL capability 'function.jsonb_array_length' is unavailable for Oracle.
- `function.jsonb_build_array` (Rejected) SQL capability 'function.jsonb_build_array' is unavailable for Oracle.
- `function.jsonb_build_object` (Rejected) SQL capability 'function.jsonb_build_object' is unavailable for Oracle.
- `function.jsonb_extract` (Rejected) SQL capability 'function.jsonb_extract' is unavailable for Oracle.
- `function.jsonb_extract_path` (Rejected) SQL capability 'function.jsonb_extract_path' is unavailable for Oracle.
- `function.jsonb_extract_path_text` (Rejected) SQL capability 'function.jsonb_extract_path_text' is unavailable for Oracle.
- `function.jsonb_group_array` (Rejected) SQL capability 'function.jsonb_group_array' is unavailable for Oracle.
- `function.jsonb_group_object` (Rejected) SQL capability 'function.jsonb_group_object' is unavailable for Oracle.
- `function.jsonb_insert` (Rejected) SQL capability 'function.jsonb_insert' is unavailable for Oracle.
- `function.jsonb_object` (Rejected) SQL capability 'function.jsonb_object' is unavailable for Oracle.
- `function.jsonb_object_agg` (Rejected) SQL capability 'function.jsonb_object_agg' is unavailable for Oracle.
- `function.jsonb_object_agg_strict` (Rejected) SQL capability 'function.jsonb_object_agg_strict' is unavailable for Oracle.
- `function.jsonb_object_agg_unique` (Rejected) SQL capability 'function.jsonb_object_agg_unique' is unavailable for Oracle.
- `function.jsonb_object_agg_unique_strict` (Rejected) SQL capability 'function.jsonb_object_agg_unique_strict' is unavailable for Oracle.
- `function.jsonb_patch` (Rejected) SQL capability 'function.jsonb_patch' is unavailable for Oracle.
- `function.jsonb_path_exists` (Rejected) SQL capability 'function.jsonb_path_exists' is unavailable for Oracle.
- `function.jsonb_path_exists_opr` (Rejected) SQL capability 'function.jsonb_path_exists_opr' is unavailable for Oracle.
- `function.jsonb_path_exists_tz` (Rejected) SQL capability 'function.jsonb_path_exists_tz' is unavailable for Oracle.
- `function.jsonb_path_match` (Rejected) SQL capability 'function.jsonb_path_match' is unavailable for Oracle.
- `function.jsonb_path_match_opr` (Rejected) SQL capability 'function.jsonb_path_match_opr' is unavailable for Oracle.
- `function.jsonb_path_match_tz` (Rejected) SQL capability 'function.jsonb_path_match_tz' is unavailable for Oracle.
- `function.jsonb_path_query_array` (Rejected) SQL capability 'function.jsonb_path_query_array' is unavailable for Oracle.
- `function.jsonb_path_query_array_tz` (Rejected) SQL capability 'function.jsonb_path_query_array_tz' is unavailable for Oracle.
- `function.jsonb_path_query_first` (Rejected) SQL capability 'function.jsonb_path_query_first' is unavailable for Oracle.
- `function.jsonb_path_query_first_tz` (Rejected) SQL capability 'function.jsonb_path_query_first_tz' is unavailable for Oracle.
- `function.jsonb_pretty` (Rejected) SQL capability 'function.jsonb_pretty' is unavailable for Oracle.
- `function.jsonb_remove` (Rejected) SQL capability 'function.jsonb_remove' is unavailable for Oracle.
- `function.jsonb_replace` (Rejected) SQL capability 'function.jsonb_replace' is unavailable for Oracle.
- `function.jsonb_set` (Rejected) SQL capability 'function.jsonb_set' is unavailable for Oracle.
- `function.jsonb_set_lax` (Rejected) SQL capability 'function.jsonb_set_lax' is unavailable for Oracle.
- `function.jsonb_strip_nulls` (Rejected) SQL capability 'function.jsonb_strip_nulls' is unavailable for Oracle.
- `function.jsonb_to_tsvector` (Rejected) SQL capability 'function.jsonb_to_tsvector' is unavailable for Oracle.
- `function.jsonb_typeof` (Rejected) SQL capability 'function.jsonb_typeof' is unavailable for Oracle.
- `function.julianday` (Rejected) SQL capability 'function.julianday' is unavailable for Oracle.
- `function.justify_days` (Rejected) SQL capability 'function.justify_days' is unavailable for Oracle.
- `function.justify_hours` (Rejected) SQL capability 'function.justify_hours' is unavailable for Oracle.
- `function.justify_interval` (Rejected) SQL capability 'function.justify_interval' is unavailable for Oracle.
- `function.kurtosis_pop` (Supported) Native-only KURTOSIS_POP accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.kurtosis_samp` (Supported) Native-only KURTOSIS_SAMP accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.l1_distance` (Rejected) SQL capability 'function.l1_distance' requires the tested Oracle 23.26+ profile.
- `function.l2_distance` (Rejected) SQL capability 'function.l2_distance' requires the tested Oracle 23.26+ profile.
- `function.lag` (Supported) Core models LAG as a Window function with 1 to 3 arguments. Argument, window and provider restrictions still apply.
- `function.lag.negative_offset` (Supported) Core permits a negative literal offset for LAG. Server execution is not verified.
- `function.last_day` (Supported) Native-only LAST_DAY accepts 1 argument(s). Types and semantics follow the server.
- `function.last_insert_id` (Rejected) SQL capability 'function.last_insert_id' is unavailable for Oracle.
- `function.last_insert_rowid` (Rejected) SQL capability 'function.last_insert_rowid' is unavailable for Oracle.
- `function.last_value` (Supported) Core models LAST_VALUE as a Window function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.lcase` (Rejected) SQL capability 'function.lcase' is unavailable for Oracle.
- `function.lcm` (Rejected) SQL capability 'function.lcm' is unavailable for Oracle.
- `function.lead` (Supported) Core models LEAD as a Window function with 1 to 3 arguments. Argument, window and provider restrictions still apply.
- `function.lead.negative_offset` (Supported) Core permits a negative literal offset for LEAD. Server execution is not verified.
- `function.least` (Supported) Native-only LEAST accepts at least 1 argument(s). Types and semantics follow the server.
- `function.left` (Rejected) SQL capability 'function.left' is unavailable for Oracle.
- `function.left_shift` (Rejected) SQL capability 'function.left_shift' is unavailable for Oracle.
- `function.length2` (Supported) Native-only LENGTH2 accepts 1 argument(s). Types and semantics follow the server.
- `function.length4` (Supported) Native-only LENGTH4 accepts 1 argument(s). Types and semantics follow the server.
- `function.lengthb` (Supported) Native-only LENGTHB accepts 1 argument(s). Types and semantics follow the server.
- `function.lengthc` (Supported) Native-only LENGTHC accepts 1 argument(s). Types and semantics follow the server.
- `function.like` (Rejected) SQL capability 'function.like' is unavailable for Oracle.
- `function.like_escape` (Rejected) SQL capability 'function.like_escape' is unavailable for Oracle.
- `function.likely` (Rejected) SQL capability 'function.likely' is unavailable for Oracle.
- `function.line` (Rejected) SQL capability 'function.line' is unavailable for Oracle.
- `function.ln` (Supported) Native-only LN accepts 1 argument(s). Types and semantics follow the server.
- `function.lnnvl` (Supported) Native-only LNNVL accepts 1 argument(s). Types and semantics follow the server.
- `function.log` (Supported) Native-only LOG accepts 2 argument(s). Base and argument order follow the server.
- `function.log10` (Rejected) SQL capability 'function.log10' is unavailable for Oracle.
- `function.log2` (Rejected) SQL capability 'function.log2' is unavailable for Oracle.
- `function.lower` (Supported) Core models LOWER as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.lower_inc` (Rejected) SQL capability 'function.lower_inc' is unavailable for Oracle.
- `function.lower_inf` (Rejected) SQL capability 'function.lower_inf' is unavailable for Oracle.
- `function.lpad` (Supported) Native-only LPAD accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.lseg` (Rejected) SQL capability 'function.lseg' is unavailable for Oracle.
- `function.ltrim` (Supported) Core models LTRIM as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.macaddr` (Rejected) SQL capability 'function.macaddr' is unavailable for Oracle.
- `function.macaddr8` (Rejected) SQL capability 'function.macaddr8' is unavailable for Oracle.
- `function.macaddr8_set7bit` (Rejected) SQL capability 'function.macaddr8_set7bit' is unavailable for Oracle.
- `function.make_date` (Rejected) SQL capability 'function.make_date' is unavailable for Oracle.
- `function.make_dbkey` (Rejected) SQL capability 'function.make_dbkey' is unavailable for Oracle.
- `function.make_interval` (Rejected) SQL capability 'function.make_interval' is unavailable for Oracle.
- `function.make_set` (Rejected) SQL capability 'function.make_set' is unavailable for Oracle.
- `function.make_time` (Rejected) SQL capability 'function.make_time' is unavailable for Oracle.
- `function.make_timestamp` (Rejected) SQL capability 'function.make_timestamp' is unavailable for Oracle.
- `function.make_timestamptz` (Rejected) SQL capability 'function.make_timestamptz' is unavailable for Oracle.
- `function.makedate` (Rejected) SQL capability 'function.makedate' is unavailable for Oracle.
- `function.maketime` (Rejected) SQL capability 'function.maketime' is unavailable for Oracle.
- `function.masklen` (Rejected) SQL capability 'function.masklen' is unavailable for Oracle.
- `function.max` (Supported) Core models MAX as a Aggregate function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.maxvalue` (Rejected) SQL capability 'function.maxvalue' is unavailable for Oracle.
- `function.mbrcontains` (Rejected) SQL capability 'function.mbrcontains' is unavailable for Oracle.
- `function.mbrcoveredby` (Rejected) SQL capability 'function.mbrcoveredby' is unavailable for Oracle.
- `function.mbrcovers` (Rejected) SQL capability 'function.mbrcovers' is unavailable for Oracle.
- `function.mbrdisjoint` (Rejected) SQL capability 'function.mbrdisjoint' is unavailable for Oracle.
- `function.mbrequals` (Rejected) SQL capability 'function.mbrequals' is unavailable for Oracle.
- `function.mbrintersects` (Rejected) SQL capability 'function.mbrintersects' is unavailable for Oracle.
- `function.mbroverlaps` (Rejected) SQL capability 'function.mbroverlaps' is unavailable for Oracle.
- `function.mbrtouches` (Rejected) SQL capability 'function.mbrtouches' is unavailable for Oracle.
- `function.mbrwithin` (Rejected) SQL capability 'function.mbrwithin' is unavailable for Oracle.
- `function.md5` (Rejected) SQL capability 'function.md5' is unavailable for Oracle.
- `function.median` (Supported) Native-only MEDIAN accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.mid` (Rejected) SQL capability 'function.mid' is unavailable for Oracle.
- `function.min` (Supported) Core models MIN as a Aggregate function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.min_scale` (Rejected) SQL capability 'function.min_scale' is unavailable for Oracle.
- `function.minvalue` (Rejected) SQL capability 'function.minvalue' is unavailable for Oracle.
- `function.mod` (Supported) Native-only MOD accepts 2 argument(s). Types and semantics follow the server.
- `function.money` (Rejected) SQL capability 'function.money' is unavailable for Oracle.
- `function.monthname` (Rejected) SQL capability 'function.monthname' is unavailable for Oracle.
- `function.months_between` (Supported) Native-only MONTHS_BETWEEN accepts 2 argument(s). Types and semantics follow the server.
- `function.multirange` (Rejected) SQL capability 'function.multirange' is unavailable for Oracle.
- `function.name` (Rejected) SQL capability 'function.name' is unavailable for Oracle.
- `function.name_const` (Rejected) SQL capability 'function.name_const' is unavailable for Oracle.
- `function.nanvl` (Supported) Native-only NANVL accepts 2 argument(s). Types and semantics follow the server.
- `function.nchar` (Rejected) SQL capability 'function.nchar' is unavailable for Oracle.
- `function.nchr` (Supported) Native-only NCHR accepts 1 argument(s). Types and semantics follow the server.
- `function.netmask` (Rejected) SQL capability 'function.netmask' is unavailable for Oracle.
- `function.network` (Rejected) SQL capability 'function.network' is unavailable for Oracle.
- `function.network_larger` (Rejected) SQL capability 'function.network_larger' is unavailable for Oracle.
- `function.network_smaller` (Rejected) SQL capability 'function.network_smaller' is unavailable for Oracle.
- `function.new_time` (Supported) Native-only NEW_TIME accepts 3 argument(s). Types and semantics follow the server.
- `function.next_day` (Supported) Native-only NEXT_DAY accepts 2 argument(s). Types and semantics follow the server.
- `function.nls_charset_decl_len` (Supported) Native-only NLS_CHARSET_DECL_LEN accepts 2 argument(s). Types and semantics follow the server.
- `function.nls_charset_id` (Supported) Native-only NLS_CHARSET_ID accepts 1 argument(s). Types and semantics follow the server.
- `function.nls_charset_name` (Supported) Native-only NLS_CHARSET_NAME accepts 1 argument(s). Types and semantics follow the server.
- `function.nls_collation_id` (Rejected) SQL capability 'function.nls_collation_id' requires Oracle 12.2+.
- `function.nls_collation_name` (Rejected) SQL capability 'function.nls_collation_name' requires Oracle 12.2+.
- `function.nls_initcap` (Supported) Native-only NLS_INITCAP accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.nls_lower` (Supported) Native-only NLS_LOWER accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.nls_upper` (Supported) Native-only NLS_UPPER accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.nlssort` (Supported) Native-only NLSSORT accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.normalize` (Rejected) SQL capability 'function.normalize' is unavailable for Oracle.
- `function.normalize_decfloat` (Rejected) SQL capability 'function.normalize_decfloat' is unavailable for Oracle.
- `function.notlike` (Rejected) SQL capability 'function.notlike' is unavailable for Oracle.
- `function.npoints` (Rejected) SQL capability 'function.npoints' is unavailable for Oracle.
- `function.nth_value` (Supported) Core models NTH_VALUE as a Window function with 2 to 2 arguments. Argument, window and provider restrictions still apply.
- `function.ntile` (Supported) Core models NTILE as a Window function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.nullif` (Supported) Core models NULLIF as a Scalar function with 2 to 2 arguments. Argument, window and provider restrictions still apply.
- `function.num_nonnulls` (Rejected) SQL capability 'function.num_nonnulls' is unavailable for Oracle.
- `function.num_nulls` (Rejected) SQL capability 'function.num_nulls' is unavailable for Oracle.
- `function.numeric` (Rejected) SQL capability 'function.numeric' is unavailable for Oracle.
- `function.numeric_div_trunc` (Rejected) SQL capability 'function.numeric_div_trunc' is unavailable for Oracle.
- `function.numeric_exp` (Rejected) SQL capability 'function.numeric_exp' is unavailable for Oracle.
- `function.numeric_inc` (Rejected) SQL capability 'function.numeric_inc' is unavailable for Oracle.
- `function.numeric_larger` (Rejected) SQL capability 'function.numeric_larger' is unavailable for Oracle.
- `function.numeric_ln` (Rejected) SQL capability 'function.numeric_ln' is unavailable for Oracle.
- `function.numeric_log` (Rejected) SQL capability 'function.numeric_log' is unavailable for Oracle.
- `function.numeric_smaller` (Rejected) SQL capability 'function.numeric_smaller' is unavailable for Oracle.
- `function.numeric_sqrt` (Rejected) SQL capability 'function.numeric_sqrt' is unavailable for Oracle.
- `function.nummultirange` (Rejected) SQL capability 'function.nummultirange' is unavailable for Oracle.
- `function.numnode` (Rejected) SQL capability 'function.numnode' is unavailable for Oracle.
- `function.numrange` (Rejected) SQL capability 'function.numrange' is unavailable for Oracle.
- `function.numrange_subdiff` (Rejected) SQL capability 'function.numrange_subdiff' is unavailable for Oracle.
- `function.numtodsinterval` (Supported) Native-only NUMTODSINTERVAL accepts 2 argument(s). Types and semantics follow the server.
- `function.numtoyminterval` (Supported) Native-only NUMTOYMINTERVAL accepts 2 argument(s). Types and semantics follow the server.
- `function.nvl2` (Supported) Native-only NVL2 accepts 3 argument(s). Types and semantics follow the server.
- `function.obj_description` (Rejected) SQL capability 'function.obj_description' is unavailable for Oracle.
- `function.oct` (Rejected) SQL capability 'function.oct' is unavailable for Oracle.
- `function.octet_length` (Rejected) SQL capability 'function.octet_length' is unavailable for Oracle.
- `function.oid` (Rejected) SQL capability 'function.oid' is unavailable for Oracle.
- `function.oidlarger` (Rejected) SQL capability 'function.oidlarger' is unavailable for Oracle.
- `function.oidsmaller` (Rejected) SQL capability 'function.oidsmaller' is unavailable for Oracle.
- `function.ora_hash` (Supported) Native-only ORA_HASH accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.oracle_sysdate` (Supported) Oracle bare SYSDATE is represented as a dedicated server-clock DATE semantic and emitted natively without parentheses.
- `function.ord` (Rejected) SQL capability 'function.ord' is unavailable for Oracle.
- `function.overlaps` (Rejected) SQL capability 'function.overlaps' is unavailable for Oracle.
- `function.overlay` (Rejected) SQL capability 'function.overlay' is unavailable for Oracle.
- `function.parse_ident` (Rejected) SQL capability 'function.parse_ident' is unavailable for Oracle.
- `function.path` (Rejected) SQL capability 'function.path' is unavailable for Oracle.
- `function.patindex` (Rejected) SQL capability 'function.patindex' is unavailable for Oracle.
- `function.pclose` (Rejected) SQL capability 'function.pclose' is unavailable for Oracle.
- `function.percent_rank` (Supported) Core models PERCENT_RANK as a Window function with 0 to 0 arguments. Argument, window and provider restrictions still apply.
- `function.period_add` (Rejected) SQL capability 'function.period_add' is unavailable for Oracle.
- `function.period_diff` (Rejected) SQL capability 'function.period_diff' is unavailable for Oracle.
- `function.pg_backend_pid` (Rejected) SQL capability 'function.pg_backend_pid' is unavailable for Oracle.
- `function.pg_basetype` (Rejected) SQL capability 'function.pg_basetype' is unavailable for Oracle.
- `function.pg_blocking_pids` (Rejected) SQL capability 'function.pg_blocking_pids' is unavailable for Oracle.
- `function.pg_char_to_encoding` (Rejected) SQL capability 'function.pg_char_to_encoding' is unavailable for Oracle.
- `function.pg_client_encoding` (Rejected) SQL capability 'function.pg_client_encoding' is unavailable for Oracle.
- `function.pg_collation_actual_version` (Rejected) SQL capability 'function.pg_collation_actual_version' is unavailable for Oracle.
- `function.pg_collation_for` (Rejected) SQL capability 'function.pg_collation_for' is unavailable for Oracle.
- `function.pg_collation_is_visible` (Rejected) SQL capability 'function.pg_collation_is_visible' is unavailable for Oracle.
- `function.pg_column_compression` (Rejected) SQL capability 'function.pg_column_compression' is unavailable for Oracle.
- `function.pg_column_is_updatable` (Rejected) SQL capability 'function.pg_column_is_updatable' is unavailable for Oracle.
- `function.pg_column_size` (Rejected) SQL capability 'function.pg_column_size' is unavailable for Oracle.
- `function.pg_column_toast_chunk_id` (Rejected) SQL capability 'function.pg_column_toast_chunk_id' is unavailable for Oracle.
- `function.pg_conf_load_time` (Rejected) SQL capability 'function.pg_conf_load_time' is unavailable for Oracle.
- `function.pg_conversion_is_visible` (Rejected) SQL capability 'function.pg_conversion_is_visible' is unavailable for Oracle.
- `function.pg_current_snapshot` (Rejected) SQL capability 'function.pg_current_snapshot' is unavailable for Oracle.
- `function.pg_current_wal_flush_lsn` (Rejected) SQL capability 'function.pg_current_wal_flush_lsn' is unavailable for Oracle.
- `function.pg_current_wal_insert_lsn` (Rejected) SQL capability 'function.pg_current_wal_insert_lsn' is unavailable for Oracle.
- `function.pg_current_wal_lsn` (Rejected) SQL capability 'function.pg_current_wal_lsn' is unavailable for Oracle.
- `function.pg_database_collation_actual_version` (Rejected) SQL capability 'function.pg_database_collation_actual_version' is unavailable for Oracle.
- `function.pg_database_size` (Rejected) SQL capability 'function.pg_database_size' is unavailable for Oracle.
- `function.pg_describe_object` (Rejected) SQL capability 'function.pg_describe_object' is unavailable for Oracle.
- `function.pg_encoding_max_length` (Rejected) SQL capability 'function.pg_encoding_max_length' is unavailable for Oracle.
- `function.pg_encoding_to_char` (Rejected) SQL capability 'function.pg_encoding_to_char' is unavailable for Oracle.
- `function.pg_function_is_visible` (Rejected) SQL capability 'function.pg_function_is_visible' is unavailable for Oracle.
- `function.pg_get_function_arg_default` (Rejected) SQL capability 'function.pg_get_function_arg_default' is unavailable for Oracle.
- `function.pg_get_function_arguments` (Rejected) SQL capability 'function.pg_get_function_arguments' is unavailable for Oracle.
- `function.pg_get_function_identity_arguments` (Rejected) SQL capability 'function.pg_get_function_identity_arguments' is unavailable for Oracle.
- `function.pg_get_function_result` (Rejected) SQL capability 'function.pg_get_function_result' is unavailable for Oracle.
- `function.pg_get_function_sqlbody` (Rejected) SQL capability 'function.pg_get_function_sqlbody' is unavailable for Oracle.
- `function.pg_get_functiondef` (Rejected) SQL capability 'function.pg_get_functiondef' is unavailable for Oracle.
- `function.pg_get_partition_constraintdef` (Rejected) SQL capability 'function.pg_get_partition_constraintdef' is unavailable for Oracle.
- `function.pg_get_partkeydef` (Rejected) SQL capability 'function.pg_get_partkeydef' is unavailable for Oracle.
- `function.pg_get_replica_identity_index` (Rejected) SQL capability 'function.pg_get_replica_identity_index' is unavailable for Oracle.
- `function.pg_get_serial_sequence` (Rejected) SQL capability 'function.pg_get_serial_sequence' is unavailable for Oracle.
- `function.pg_get_statisticsobjdef` (Rejected) SQL capability 'function.pg_get_statisticsobjdef' is unavailable for Oracle.
- `function.pg_get_statisticsobjdef_columns` (Rejected) SQL capability 'function.pg_get_statisticsobjdef_columns' is unavailable for Oracle.
- `function.pg_get_statisticsobjdef_expressions` (Rejected) SQL capability 'function.pg_get_statisticsobjdef_expressions' is unavailable for Oracle.
- `function.pg_get_userbyid` (Rejected) SQL capability 'function.pg_get_userbyid' is unavailable for Oracle.
- `function.pg_has_role` (Rejected) SQL capability 'function.pg_has_role' is unavailable for Oracle.
- `function.pg_index_column_has_property` (Rejected) SQL capability 'function.pg_index_column_has_property' is unavailable for Oracle.
- `function.pg_index_has_property` (Rejected) SQL capability 'function.pg_index_has_property' is unavailable for Oracle.
- `function.pg_indexam_has_property` (Rejected) SQL capability 'function.pg_indexam_has_property' is unavailable for Oracle.
- `function.pg_indexes_size` (Rejected) SQL capability 'function.pg_indexes_size' is unavailable for Oracle.
- `function.pg_input_error_info` (Rejected) SQL capability 'function.pg_input_error_info' is unavailable for Oracle.
- `function.pg_input_is_valid` (Rejected) SQL capability 'function.pg_input_is_valid' is unavailable for Oracle.
- `function.pg_is_in_recovery` (Rejected) SQL capability 'function.pg_is_in_recovery' is unavailable for Oracle.
- `function.pg_is_other_temp_schema` (Rejected) SQL capability 'function.pg_is_other_temp_schema' is unavailable for Oracle.
- `function.pg_jit_available` (Rejected) SQL capability 'function.pg_jit_available' is unavailable for Oracle.
- `function.pg_last_wal_receive_lsn` (Rejected) SQL capability 'function.pg_last_wal_receive_lsn' is unavailable for Oracle.
- `function.pg_last_wal_replay_lsn` (Rejected) SQL capability 'function.pg_last_wal_replay_lsn' is unavailable for Oracle.
- `function.pg_last_xact_replay_timestamp` (Rejected) SQL capability 'function.pg_last_xact_replay_timestamp' is unavailable for Oracle.
- `function.pg_lsn` (Rejected) SQL capability 'function.pg_lsn' is unavailable for Oracle.
- `function.pg_lsn_larger` (Rejected) SQL capability 'function.pg_lsn_larger' is unavailable for Oracle.
- `function.pg_lsn_smaller` (Rejected) SQL capability 'function.pg_lsn_smaller' is unavailable for Oracle.
- `function.pg_my_temp_schema` (Rejected) SQL capability 'function.pg_my_temp_schema' is unavailable for Oracle.
- `function.pg_notification_queue_usage` (Rejected) SQL capability 'function.pg_notification_queue_usage' is unavailable for Oracle.
- `function.pg_opclass_is_visible` (Rejected) SQL capability 'function.pg_opclass_is_visible' is unavailable for Oracle.
- `function.pg_operator_is_visible` (Rejected) SQL capability 'function.pg_operator_is_visible' is unavailable for Oracle.
- `function.pg_opfamily_is_visible` (Rejected) SQL capability 'function.pg_opfamily_is_visible' is unavailable for Oracle.
- `function.pg_partition_root` (Rejected) SQL capability 'function.pg_partition_root' is unavailable for Oracle.
- `function.pg_postmaster_start_time` (Rejected) SQL capability 'function.pg_postmaster_start_time' is unavailable for Oracle.
- `function.pg_relation_filenode` (Rejected) SQL capability 'function.pg_relation_filenode' is unavailable for Oracle.
- `function.pg_relation_filepath` (Rejected) SQL capability 'function.pg_relation_filepath' is unavailable for Oracle.
- `function.pg_relation_is_publishable` (Rejected) SQL capability 'function.pg_relation_is_publishable' is unavailable for Oracle.
- `function.pg_relation_is_updatable` (Rejected) SQL capability 'function.pg_relation_is_updatable' is unavailable for Oracle.
- `function.pg_relation_size` (Rejected) SQL capability 'function.pg_relation_size' is unavailable for Oracle.
- `function.pg_safe_snapshot_blocking_pids` (Rejected) SQL capability 'function.pg_safe_snapshot_blocking_pids' is unavailable for Oracle.
- `function.pg_settings_get_flags` (Rejected) SQL capability 'function.pg_settings_get_flags' is unavailable for Oracle.
- `function.pg_size_bytes` (Rejected) SQL capability 'function.pg_size_bytes' is unavailable for Oracle.
- `function.pg_size_pretty` (Rejected) SQL capability 'function.pg_size_pretty' is unavailable for Oracle.
- `function.pg_snapshot_xmax` (Rejected) SQL capability 'function.pg_snapshot_xmax' is unavailable for Oracle.
- `function.pg_snapshot_xmin` (Rejected) SQL capability 'function.pg_snapshot_xmin' is unavailable for Oracle.
- `function.pg_stat_get_analyze_count` (Rejected) SQL capability 'function.pg_stat_get_analyze_count' is unavailable for Oracle.
- `function.pg_stat_get_autoanalyze_count` (Rejected) SQL capability 'function.pg_stat_get_autoanalyze_count' is unavailable for Oracle.
- `function.pg_stat_get_autovacuum_count` (Rejected) SQL capability 'function.pg_stat_get_autovacuum_count' is unavailable for Oracle.
- `function.pg_stat_get_backend_activity_start` (Rejected) SQL capability 'function.pg_stat_get_backend_activity_start' is unavailable for Oracle.
- `function.pg_stat_get_backend_client_port` (Rejected) SQL capability 'function.pg_stat_get_backend_client_port' is unavailable for Oracle.
- `function.pg_stat_get_backend_dbid` (Rejected) SQL capability 'function.pg_stat_get_backend_dbid' is unavailable for Oracle.
- `function.pg_stat_get_backend_pid` (Rejected) SQL capability 'function.pg_stat_get_backend_pid' is unavailable for Oracle.
- `function.pg_stat_get_backend_start` (Rejected) SQL capability 'function.pg_stat_get_backend_start' is unavailable for Oracle.
- `function.pg_stat_get_backend_userid` (Rejected) SQL capability 'function.pg_stat_get_backend_userid' is unavailable for Oracle.
- `function.pg_stat_get_backend_wait_event` (Rejected) SQL capability 'function.pg_stat_get_backend_wait_event' is unavailable for Oracle.
- `function.pg_stat_get_backend_wait_event_type` (Rejected) SQL capability 'function.pg_stat_get_backend_wait_event_type' is unavailable for Oracle.
- `function.pg_stat_get_backend_xact_start` (Rejected) SQL capability 'function.pg_stat_get_backend_xact_start' is unavailable for Oracle.
- `function.pg_stat_get_bgwriter_buf_written_clean` (Rejected) SQL capability 'function.pg_stat_get_bgwriter_buf_written_clean' is unavailable for Oracle.
- `function.pg_stat_get_bgwriter_maxwritten_clean` (Rejected) SQL capability 'function.pg_stat_get_bgwriter_maxwritten_clean' is unavailable for Oracle.
- `function.pg_stat_get_blocks_fetched` (Rejected) SQL capability 'function.pg_stat_get_blocks_fetched' is unavailable for Oracle.
- `function.pg_stat_get_blocks_hit` (Rejected) SQL capability 'function.pg_stat_get_blocks_hit' is unavailable for Oracle.
- `function.pg_stat_get_buf_alloc` (Rejected) SQL capability 'function.pg_stat_get_buf_alloc' is unavailable for Oracle.
- `function.pg_stat_get_checkpointer_buffers_written` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_buffers_written' is unavailable for Oracle.
- `function.pg_stat_get_checkpointer_num_requested` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_num_requested' is unavailable for Oracle.
- `function.pg_stat_get_checkpointer_num_timed` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_num_timed' is unavailable for Oracle.
- `function.pg_stat_get_checkpointer_restartpoints_performed` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_restartpoints_performed' is unavailable for Oracle.
- `function.pg_stat_get_checkpointer_restartpoints_requested` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_restartpoints_requested' is unavailable for Oracle.
- `function.pg_stat_get_checkpointer_restartpoints_timed` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_restartpoints_timed' is unavailable for Oracle.
- `function.pg_stat_get_checkpointer_sync_time` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_sync_time' is unavailable for Oracle.
- `function.pg_stat_get_checkpointer_write_time` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_write_time' is unavailable for Oracle.
- `function.pg_stat_get_db_active_time` (Rejected) SQL capability 'function.pg_stat_get_db_active_time' is unavailable for Oracle.
- `function.pg_stat_get_db_blk_read_time` (Rejected) SQL capability 'function.pg_stat_get_db_blk_read_time' is unavailable for Oracle.
- `function.pg_stat_get_db_blk_write_time` (Rejected) SQL capability 'function.pg_stat_get_db_blk_write_time' is unavailable for Oracle.
- `function.pg_stat_get_db_blocks_fetched` (Rejected) SQL capability 'function.pg_stat_get_db_blocks_fetched' is unavailable for Oracle.
- `function.pg_stat_get_db_blocks_hit` (Rejected) SQL capability 'function.pg_stat_get_db_blocks_hit' is unavailable for Oracle.
- `function.pg_stat_get_db_checksum_failures` (Rejected) SQL capability 'function.pg_stat_get_db_checksum_failures' is unavailable for Oracle.
- `function.pg_stat_get_db_checksum_last_failure` (Rejected) SQL capability 'function.pg_stat_get_db_checksum_last_failure' is unavailable for Oracle.
- `function.pg_stat_get_db_conflict_all` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_all' is unavailable for Oracle.
- `function.pg_stat_get_db_conflict_bufferpin` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_bufferpin' is unavailable for Oracle.
- `function.pg_stat_get_db_conflict_lock` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_lock' is unavailable for Oracle.
- `function.pg_stat_get_db_conflict_logicalslot` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_logicalslot' is unavailable for Oracle.
- `function.pg_stat_get_db_conflict_snapshot` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_snapshot' is unavailable for Oracle.
- `function.pg_stat_get_db_conflict_startup_deadlock` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_startup_deadlock' is unavailable for Oracle.
- `function.pg_stat_get_db_conflict_tablespace` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_tablespace' is unavailable for Oracle.
- `function.pg_stat_get_db_deadlocks` (Rejected) SQL capability 'function.pg_stat_get_db_deadlocks' is unavailable for Oracle.
- `function.pg_stat_get_db_idle_in_transaction_time` (Rejected) SQL capability 'function.pg_stat_get_db_idle_in_transaction_time' is unavailable for Oracle.
- `function.pg_stat_get_db_numbackends` (Rejected) SQL capability 'function.pg_stat_get_db_numbackends' is unavailable for Oracle.
- `function.pg_stat_get_db_session_time` (Rejected) SQL capability 'function.pg_stat_get_db_session_time' is unavailable for Oracle.
- `function.pg_stat_get_db_sessions` (Rejected) SQL capability 'function.pg_stat_get_db_sessions' is unavailable for Oracle.
- `function.pg_stat_get_db_sessions_abandoned` (Rejected) SQL capability 'function.pg_stat_get_db_sessions_abandoned' is unavailable for Oracle.
- `function.pg_stat_get_db_sessions_fatal` (Rejected) SQL capability 'function.pg_stat_get_db_sessions_fatal' is unavailable for Oracle.
- `function.pg_stat_get_db_sessions_killed` (Rejected) SQL capability 'function.pg_stat_get_db_sessions_killed' is unavailable for Oracle.
- `function.pg_stat_get_db_stat_reset_time` (Rejected) SQL capability 'function.pg_stat_get_db_stat_reset_time' is unavailable for Oracle.
- `function.pg_stat_get_db_temp_bytes` (Rejected) SQL capability 'function.pg_stat_get_db_temp_bytes' is unavailable for Oracle.
- `function.pg_stat_get_db_temp_files` (Rejected) SQL capability 'function.pg_stat_get_db_temp_files' is unavailable for Oracle.
- `function.pg_stat_get_db_tuples_deleted` (Rejected) SQL capability 'function.pg_stat_get_db_tuples_deleted' is unavailable for Oracle.
- `function.pg_stat_get_db_tuples_fetched` (Rejected) SQL capability 'function.pg_stat_get_db_tuples_fetched' is unavailable for Oracle.
- `function.pg_stat_get_db_tuples_inserted` (Rejected) SQL capability 'function.pg_stat_get_db_tuples_inserted' is unavailable for Oracle.
- `function.pg_stat_get_db_tuples_returned` (Rejected) SQL capability 'function.pg_stat_get_db_tuples_returned' is unavailable for Oracle.
- `function.pg_stat_get_db_tuples_updated` (Rejected) SQL capability 'function.pg_stat_get_db_tuples_updated' is unavailable for Oracle.
- `function.pg_stat_get_db_xact_commit` (Rejected) SQL capability 'function.pg_stat_get_db_xact_commit' is unavailable for Oracle.
- `function.pg_stat_get_db_xact_rollback` (Rejected) SQL capability 'function.pg_stat_get_db_xact_rollback' is unavailable for Oracle.
- `function.pg_stat_get_dead_tuples` (Rejected) SQL capability 'function.pg_stat_get_dead_tuples' is unavailable for Oracle.
- `function.pg_stat_get_function_calls` (Rejected) SQL capability 'function.pg_stat_get_function_calls' is unavailable for Oracle.
- `function.pg_stat_get_function_self_time` (Rejected) SQL capability 'function.pg_stat_get_function_self_time' is unavailable for Oracle.
- `function.pg_stat_get_function_total_time` (Rejected) SQL capability 'function.pg_stat_get_function_total_time' is unavailable for Oracle.
- `function.pg_stat_get_ins_since_vacuum` (Rejected) SQL capability 'function.pg_stat_get_ins_since_vacuum' is unavailable for Oracle.
- `function.pg_stat_get_last_analyze_time` (Rejected) SQL capability 'function.pg_stat_get_last_analyze_time' is unavailable for Oracle.
- `function.pg_stat_get_last_autoanalyze_time` (Rejected) SQL capability 'function.pg_stat_get_last_autoanalyze_time' is unavailable for Oracle.
- `function.pg_stat_get_last_autovacuum_time` (Rejected) SQL capability 'function.pg_stat_get_last_autovacuum_time' is unavailable for Oracle.
- `function.pg_stat_get_last_vacuum_time` (Rejected) SQL capability 'function.pg_stat_get_last_vacuum_time' is unavailable for Oracle.
- `function.pg_stat_get_lastscan` (Rejected) SQL capability 'function.pg_stat_get_lastscan' is unavailable for Oracle.
- `function.pg_stat_get_live_tuples` (Rejected) SQL capability 'function.pg_stat_get_live_tuples' is unavailable for Oracle.
- `function.pg_stat_get_mod_since_analyze` (Rejected) SQL capability 'function.pg_stat_get_mod_since_analyze' is unavailable for Oracle.
- `function.pg_stat_get_numscans` (Rejected) SQL capability 'function.pg_stat_get_numscans' is unavailable for Oracle.
- `function.pg_stat_get_snapshot_timestamp` (Rejected) SQL capability 'function.pg_stat_get_snapshot_timestamp' is unavailable for Oracle.
- `function.pg_stat_get_tuples_deleted` (Rejected) SQL capability 'function.pg_stat_get_tuples_deleted' is unavailable for Oracle.
- `function.pg_stat_get_tuples_fetched` (Rejected) SQL capability 'function.pg_stat_get_tuples_fetched' is unavailable for Oracle.
- `function.pg_stat_get_tuples_hot_updated` (Rejected) SQL capability 'function.pg_stat_get_tuples_hot_updated' is unavailable for Oracle.
- `function.pg_stat_get_tuples_inserted` (Rejected) SQL capability 'function.pg_stat_get_tuples_inserted' is unavailable for Oracle.
- `function.pg_stat_get_tuples_newpage_updated` (Rejected) SQL capability 'function.pg_stat_get_tuples_newpage_updated' is unavailable for Oracle.
- `function.pg_stat_get_tuples_returned` (Rejected) SQL capability 'function.pg_stat_get_tuples_returned' is unavailable for Oracle.
- `function.pg_stat_get_tuples_updated` (Rejected) SQL capability 'function.pg_stat_get_tuples_updated' is unavailable for Oracle.
- `function.pg_stat_get_vacuum_count` (Rejected) SQL capability 'function.pg_stat_get_vacuum_count' is unavailable for Oracle.
- `function.pg_stat_get_xact_blocks_fetched` (Rejected) SQL capability 'function.pg_stat_get_xact_blocks_fetched' is unavailable for Oracle.
- `function.pg_stat_get_xact_blocks_hit` (Rejected) SQL capability 'function.pg_stat_get_xact_blocks_hit' is unavailable for Oracle.
- `function.pg_stat_get_xact_function_calls` (Rejected) SQL capability 'function.pg_stat_get_xact_function_calls' is unavailable for Oracle.
- `function.pg_stat_get_xact_function_self_time` (Rejected) SQL capability 'function.pg_stat_get_xact_function_self_time' is unavailable for Oracle.
- `function.pg_stat_get_xact_function_total_time` (Rejected) SQL capability 'function.pg_stat_get_xact_function_total_time' is unavailable for Oracle.
- `function.pg_stat_get_xact_numscans` (Rejected) SQL capability 'function.pg_stat_get_xact_numscans' is unavailable for Oracle.
- `function.pg_stat_get_xact_tuples_deleted` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_deleted' is unavailable for Oracle.
- `function.pg_stat_get_xact_tuples_fetched` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_fetched' is unavailable for Oracle.
- `function.pg_stat_get_xact_tuples_hot_updated` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_hot_updated' is unavailable for Oracle.
- `function.pg_stat_get_xact_tuples_inserted` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_inserted' is unavailable for Oracle.
- `function.pg_stat_get_xact_tuples_newpage_updated` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_newpage_updated' is unavailable for Oracle.
- `function.pg_stat_get_xact_tuples_returned` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_returned' is unavailable for Oracle.
- `function.pg_stat_get_xact_tuples_updated` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_updated' is unavailable for Oracle.
- `function.pg_statistics_obj_is_visible` (Rejected) SQL capability 'function.pg_statistics_obj_is_visible' is unavailable for Oracle.
- `function.pg_table_is_visible` (Rejected) SQL capability 'function.pg_table_is_visible' is unavailable for Oracle.
- `function.pg_table_size` (Rejected) SQL capability 'function.pg_table_size' is unavailable for Oracle.
- `function.pg_tablespace_size` (Rejected) SQL capability 'function.pg_tablespace_size' is unavailable for Oracle.
- `function.pg_total_relation_size` (Rejected) SQL capability 'function.pg_total_relation_size' is unavailable for Oracle.
- `function.pg_trigger_depth` (Rejected) SQL capability 'function.pg_trigger_depth' is unavailable for Oracle.
- `function.pg_ts_config_is_visible` (Rejected) SQL capability 'function.pg_ts_config_is_visible' is unavailable for Oracle.
- `function.pg_ts_dict_is_visible` (Rejected) SQL capability 'function.pg_ts_dict_is_visible' is unavailable for Oracle.
- `function.pg_ts_parser_is_visible` (Rejected) SQL capability 'function.pg_ts_parser_is_visible' is unavailable for Oracle.
- `function.pg_ts_template_is_visible` (Rejected) SQL capability 'function.pg_ts_template_is_visible' is unavailable for Oracle.
- `function.pg_type_is_visible` (Rejected) SQL capability 'function.pg_type_is_visible' is unavailable for Oracle.
- `function.pg_typeof` (Rejected) SQL capability 'function.pg_typeof' is unavailable for Oracle.
- `function.pg_visible_in_snapshot` (Rejected) SQL capability 'function.pg_visible_in_snapshot' is unavailable for Oracle.
- `function.pg_wal_lsn_diff` (Rejected) SQL capability 'function.pg_wal_lsn_diff' is unavailable for Oracle.
- `function.pg_walfile_name` (Rejected) SQL capability 'function.pg_walfile_name' is unavailable for Oracle.
- `function.phraseto_tsquery` (Rejected) SQL capability 'function.phraseto_tsquery' is unavailable for Oracle.
- `function.pi` (Rejected) SQL capability 'function.pi' is unavailable for Oracle.
- `function.plainto_tsquery` (Rejected) SQL capability 'function.plainto_tsquery' is unavailable for Oracle.
- `function.point` (Rejected) SQL capability 'function.point' is unavailable for Oracle.
- `function.polygon` (Rejected) SQL capability 'function.polygon' is unavailable for Oracle.
- `function.popen` (Rejected) SQL capability 'function.popen' is unavailable for Oracle.
- `function.position` (Rejected) POSITION source syntax is unavailable for this provider. Canonical two-argument searches use its native equivalent.
- `function.pow` (Rejected) SQL capability 'function.pow' is unavailable for Oracle.
- `function.power` (Supported) Native-only POWER accepts 2 argument(s). Types and semantics follow the server.
- `function.printf` (Rejected) SQL capability 'function.printf' is unavailable for Oracle.
- `function.ps_current_thread_id` (Rejected) SQL capability 'function.ps_current_thread_id' is unavailable for Oracle.
- `function.ps_thread_id` (Rejected) SQL capability 'function.ps_thread_id' is unavailable for Oracle.
- `function.qualified` (Supported) Provider-native qualified function identifiers preserve database/schema/package qualification for same-provider compilation. Cross-provider namespace identity remains fail-closed rather than being silently reinterpreted.
- `function.quantize` (Rejected) SQL capability 'function.quantize' is unavailable for Oracle.
- `function.querytree` (Rejected) SQL capability 'function.querytree' is unavailable for Oracle.
- `function.quote` (Rejected) SQL capability 'function.quote' is unavailable for Oracle.
- `function.quote_ident` (Rejected) SQL capability 'function.quote_ident' is unavailable for Oracle.
- `function.quote_literal` (Rejected) SQL capability 'function.quote_literal' is unavailable for Oracle.
- `function.quote_nullable` (Rejected) SQL capability 'function.quote_nullable' is unavailable for Oracle.
- `function.quoted_identifier` (Supported) Provider-native quoted function identifiers preserve per-part quote intent and case-sensitive identity for same-provider compilation. Cross-provider quoted function identity remains fail-closed because delimiter, case-folding, and namespace semantics are provider-bound.
- `function.quotename` (Rejected) SQL capability 'function.quotename' is unavailable for Oracle.
- `function.radians` (Rejected) SQL capability 'function.radians' is unavailable for Oracle.
- `function.radius` (Rejected) SQL capability 'function.radius' is unavailable for Oracle.
- `function.random_bytes` (Rejected) SQL capability 'function.random_bytes' is unavailable for Oracle.
- `function.randomblob` (Rejected) SQL capability 'function.randomblob' is unavailable for Oracle.
- `function.range_agg` (Rejected) SQL capability 'function.range_agg' is unavailable for Oracle.
- `function.range_intersect_agg` (Rejected) SQL capability 'function.range_intersect_agg' is unavailable for Oracle.
- `function.range_merge` (Rejected) SQL capability 'function.range_merge' is unavailable for Oracle.
- `function.rank` (Supported) Core models RANK as a Window function with 0 to 0 arguments. Argument, window and provider restrictions still apply.
- `function.raw_to_uuid` (Rejected) SQL capability 'function.raw_to_uuid' requires the tested Oracle 23.26+ profile.
- `function.rawtohex` (Supported) Native-only RAWTOHEX accepts 1 argument(s). Types and semantics follow the server.
- `function.rawtonhex` (Supported) Native-only RAWTONHEX accepts 1 argument(s). Types and semantics follow the server.
- `function.rdb$role_in_use` (Rejected) SQL capability 'function.rdb$role_in_use' is unavailable for Oracle.
- `function.regexp_count` (Supported) Native-only REGEXP_COUNT accepts 2 to 4 argument(s). Types and semantics follow the server.
- `function.regexp_instr` (Supported) Native-only REGEXP_INSTR accepts 2 to 7 argument(s). Types and semantics follow the server.
- `function.regexp_match` (Rejected) SQL capability 'function.regexp_match' is unavailable for Oracle.
- `function.regexp_replace` (Supported) Native-only REGEXP_REPLACE accepts 3 to 6 argument(s). Types and semantics follow the server.
- `function.regexp_split_to_array` (Rejected) SQL capability 'function.regexp_split_to_array' is unavailable for Oracle.
- `function.regexp_substr` (Supported) Native-only REGEXP_SUBSTR accepts 2 to 6 argument(s). Types and semantics follow the server.
- `function.regr_avgx` (Supported) Native-only REGR_AVGX accepts 2 expression(s) without DISTINCT, FILTER or OVER.
- `function.regr_avgy` (Supported) Native-only REGR_AVGY accepts 2 expression(s) without DISTINCT, FILTER or OVER.
- `function.regr_count` (Supported) Native-only REGR_COUNT accepts 2 expression(s) without DISTINCT, FILTER or OVER.
- `function.regr_intercept` (Supported) Native-only REGR_INTERCEPT accepts 2 expression(s) without DISTINCT, FILTER or OVER.
- `function.regr_r2` (Supported) Native-only REGR_R2 accepts 2 expression(s) without DISTINCT, FILTER or OVER.
- `function.regr_slope` (Supported) Native-only REGR_SLOPE accepts 2 expression(s) without DISTINCT, FILTER or OVER.
- `function.regr_sxx` (Supported) Native-only REGR_SXX accepts 2 expression(s) without DISTINCT, FILTER or OVER.
- `function.regr_sxy` (Supported) Native-only REGR_SXY accepts 2 expression(s) without DISTINCT, FILTER or OVER.
- `function.regr_syy` (Supported) Native-only REGR_SYY accepts 2 expression(s) without DISTINCT, FILTER or OVER.
- `function.remainder` (Supported) Native-only REMAINDER accepts 2 argument(s). Types and semantics follow the server.
- `function.replace` (Supported) Native-only REPLACE accepts three arguments. Oracle also accepts two. Cross-provider collation, NULL and truncation semantics are not guaranteed.
- `function.reverse` (Supported) Native-only REVERSE accepts 1 argument(s). Types and semantics follow the server.
- `function.right` (Rejected) SQL capability 'function.right' is unavailable for Oracle.
- `function.right_shift` (Rejected) SQL capability 'function.right_shift' is unavailable for Oracle.
- `function.roles_graphml` (Rejected) SQL capability 'function.roles_graphml' is unavailable for Oracle.
- `function.round` (Supported) Core models ROUND as a Scalar function with 1 to 2 arguments. Argument, window and provider restrictions still apply.
- `function.round.one_argument` (Supported) One-argument ROUND uses an explicit zero scale on SQL Server. Numeric result types and tie handling follow the target.
- `function.round_ties_to_even` (Supported) Native-only ROUND_TIES_TO_EVEN accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.row_number` (Supported) Core models ROW_NUMBER as a Window function with 0 to 0 arguments. Argument, window and provider restrictions still apply.
- `function.row_security_active` (Rejected) SQL capability 'function.row_security_active' is unavailable for Oracle.
- `function.rowidtochar` (Supported) Native-only ROWIDTOCHAR accepts 1 argument(s). Types and semantics follow the server.
- `function.rowidtonchar` (Supported) Native-only ROWIDTONCHAR accepts 1 argument(s). Types and semantics follow the server.
- `function.rpad` (Supported) Native-only RPAD accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.rtrim` (Supported) Core models RTRIM as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.scale` (Rejected) SQL capability 'function.scale' is unavailable for Oracle.
- `function.sec_to_time` (Rejected) SQL capability 'function.sec_to_time' is unavailable for Oracle.
- `function.session_user` (Rejected) SQL capability 'function.session_user' is unavailable for Oracle.
- `function.set_bit` (Rejected) SQL capability 'function.set_bit' is unavailable for Oracle.
- `function.set_byte` (Rejected) SQL capability 'function.set_byte' is unavailable for Oracle.
- `function.set_masklen` (Rejected) SQL capability 'function.set_masklen' is unavailable for Oracle.
- `function.setweight` (Rejected) SQL capability 'function.setweight' is unavailable for Oracle.
- `function.sha` (Rejected) SQL capability 'function.sha' is unavailable for Oracle.
- `function.sha1` (Rejected) SQL capability 'function.sha1' is unavailable for Oracle.
- `function.sha2` (Rejected) SQL capability 'function.sha2' is unavailable for Oracle.
- `function.sha224` (Rejected) SQL capability 'function.sha224' is unavailable for Oracle.
- `function.sha256` (Rejected) SQL capability 'function.sha256' is unavailable for Oracle.
- `function.sha384` (Rejected) SQL capability 'function.sha384' is unavailable for Oracle.
- `function.sha512` (Rejected) SQL capability 'function.sha512' is unavailable for Oracle.
- `function.shobj_description` (Rejected) SQL capability 'function.shobj_description' is unavailable for Oracle.
- `function.sign` (Supported) Native-only SIGN accepts 1 argument(s). Types and semantics follow the server.
- `function.similar_to_escape` (Rejected) SQL capability 'function.similar_to_escape' is unavailable for Oracle.
- `function.sin` (Supported) Core models SIN as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.sind` (Rejected) SQL capability 'function.sind' is unavailable for Oracle.
- `function.sinh` (Supported) Native-only SINH accepts 1 argument(s). Types and semantics follow the server.
- `function.skewness_pop` (Supported) Native-only SKEWNESS_POP accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.skewness_samp` (Supported) Native-only SKEWNESS_SAMP accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.slope` (Rejected) SQL capability 'function.slope' is unavailable for Oracle.
- `function.soundex` (Supported) Native-only SOUNDEX accepts 1 argument(s). Types and semantics follow the server.
- `function.space` (Rejected) SQL capability 'function.space' is unavailable for Oracle.
- `function.split_part` (Rejected) SQL capability 'function.split_part' is unavailable for Oracle.
- `function.sqlite_compileoption_get` (Rejected) SQL capability 'function.sqlite_compileoption_get' is unavailable for Oracle.
- `function.sqlite_compileoption_used` (Rejected) SQL capability 'function.sqlite_compileoption_used' is unavailable for Oracle.
- `function.sqlite_source_id` (Rejected) SQL capability 'function.sqlite_source_id' is unavailable for Oracle.
- `function.sqlite_version` (Rejected) SQL capability 'function.sqlite_version' is unavailable for Oracle.
- `function.sqrt` (Supported) Core models SQRT as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.square` (Rejected) SQL capability 'function.square' is unavailable for Oracle.
- `function.st_area` (Rejected) SQL capability 'function.st_area' is unavailable for Oracle.
- `function.st_asbinary` (Rejected) SQL capability 'function.st_asbinary' is unavailable for Oracle.
- `function.st_asgeojson` (Rejected) SQL capability 'function.st_asgeojson' is unavailable for Oracle.
- `function.st_astext` (Rejected) SQL capability 'function.st_astext' is unavailable for Oracle.
- `function.st_aswkb` (Rejected) SQL capability 'function.st_aswkb' is unavailable for Oracle.
- `function.st_aswkt` (Rejected) SQL capability 'function.st_aswkt' is unavailable for Oracle.
- `function.st_buffer` (Rejected) SQL capability 'function.st_buffer' is unavailable for Oracle.
- `function.st_buffer_strategy` (Rejected) SQL capability 'function.st_buffer_strategy' is unavailable for Oracle.
- `function.st_centroid` (Rejected) SQL capability 'function.st_centroid' is unavailable for Oracle.
- `function.st_collect` (Rejected) SQL capability 'function.st_collect' is unavailable for Oracle.
- `function.st_contains` (Rejected) SQL capability 'function.st_contains' is unavailable for Oracle.
- `function.st_convexhull` (Rejected) SQL capability 'function.st_convexhull' is unavailable for Oracle.
- `function.st_crosses` (Rejected) SQL capability 'function.st_crosses' is unavailable for Oracle.
- `function.st_difference` (Rejected) SQL capability 'function.st_difference' is unavailable for Oracle.
- `function.st_dimension` (Rejected) SQL capability 'function.st_dimension' is unavailable for Oracle.
- `function.st_disjoint` (Rejected) SQL capability 'function.st_disjoint' is unavailable for Oracle.
- `function.st_distance` (Rejected) SQL capability 'function.st_distance' is unavailable for Oracle.
- `function.st_distance_sphere` (Rejected) SQL capability 'function.st_distance_sphere' is unavailable for Oracle.
- `function.st_endpoint` (Rejected) SQL capability 'function.st_endpoint' is unavailable for Oracle.
- `function.st_envelope` (Rejected) SQL capability 'function.st_envelope' is unavailable for Oracle.
- `function.st_equals` (Rejected) SQL capability 'function.st_equals' is unavailable for Oracle.
- `function.st_exteriorring` (Rejected) SQL capability 'function.st_exteriorring' is unavailable for Oracle.
- `function.st_frechetdistance` (Rejected) SQL capability 'function.st_frechetdistance' is unavailable for Oracle.
- `function.st_geohash` (Rejected) SQL capability 'function.st_geohash' is unavailable for Oracle.
- `function.st_geomcollfromtext` (Rejected) SQL capability 'function.st_geomcollfromtext' is unavailable for Oracle.
- `function.st_geomcollfromtxt` (Rejected) SQL capability 'function.st_geomcollfromtxt' is unavailable for Oracle.
- `function.st_geomcollfromwkb` (Rejected) SQL capability 'function.st_geomcollfromwkb' is unavailable for Oracle.
- `function.st_geometrycollectionfromtext` (Rejected) SQL capability 'function.st_geometrycollectionfromtext' is unavailable for Oracle.
- `function.st_geometrycollectionfromwkb` (Rejected) SQL capability 'function.st_geometrycollectionfromwkb' is unavailable for Oracle.
- `function.st_geometryfromtext` (Rejected) SQL capability 'function.st_geometryfromtext' is unavailable for Oracle.
- `function.st_geometryfromwkb` (Rejected) SQL capability 'function.st_geometryfromwkb' is unavailable for Oracle.
- `function.st_geometryn` (Rejected) SQL capability 'function.st_geometryn' is unavailable for Oracle.
- `function.st_geometrytype` (Rejected) SQL capability 'function.st_geometrytype' is unavailable for Oracle.
- `function.st_geomfromgeojson` (Rejected) SQL capability 'function.st_geomfromgeojson' is unavailable for Oracle.
- `function.st_geomfromtext` (Rejected) SQL capability 'function.st_geomfromtext' is unavailable for Oracle.
- `function.st_geomfromwkb` (Rejected) SQL capability 'function.st_geomfromwkb' is unavailable for Oracle.
- `function.st_hausdorffdistance` (Rejected) SQL capability 'function.st_hausdorffdistance' is unavailable for Oracle.
- `function.st_interiorringn` (Rejected) SQL capability 'function.st_interiorringn' is unavailable for Oracle.
- `function.st_intersection` (Rejected) SQL capability 'function.st_intersection' is unavailable for Oracle.
- `function.st_intersects` (Rejected) SQL capability 'function.st_intersects' is unavailable for Oracle.
- `function.st_isclosed` (Rejected) SQL capability 'function.st_isclosed' is unavailable for Oracle.
- `function.st_isempty` (Rejected) SQL capability 'function.st_isempty' is unavailable for Oracle.
- `function.st_issimple` (Rejected) SQL capability 'function.st_issimple' is unavailable for Oracle.
- `function.st_isvalid` (Rejected) SQL capability 'function.st_isvalid' is unavailable for Oracle.
- `function.st_latfromgeohash` (Rejected) SQL capability 'function.st_latfromgeohash' is unavailable for Oracle.
- `function.st_latitude` (Rejected) SQL capability 'function.st_latitude' is unavailable for Oracle.
- `function.st_length` (Rejected) SQL capability 'function.st_length' is unavailable for Oracle.
- `function.st_linefromtext` (Rejected) SQL capability 'function.st_linefromtext' is unavailable for Oracle.
- `function.st_linefromwkb` (Rejected) SQL capability 'function.st_linefromwkb' is unavailable for Oracle.
- `function.st_lineinterpolatepoint` (Rejected) SQL capability 'function.st_lineinterpolatepoint' is unavailable for Oracle.
- `function.st_lineinterpolatepoints` (Rejected) SQL capability 'function.st_lineinterpolatepoints' is unavailable for Oracle.
- `function.st_linestringfromtext` (Rejected) SQL capability 'function.st_linestringfromtext' is unavailable for Oracle.
- `function.st_linestringfromwkb` (Rejected) SQL capability 'function.st_linestringfromwkb' is unavailable for Oracle.
- `function.st_longfromgeohash` (Rejected) SQL capability 'function.st_longfromgeohash' is unavailable for Oracle.
- `function.st_longitude` (Rejected) SQL capability 'function.st_longitude' is unavailable for Oracle.
- `function.st_makeenvelope` (Rejected) SQL capability 'function.st_makeenvelope' is unavailable for Oracle.
- `function.st_mlinefromtext` (Rejected) SQL capability 'function.st_mlinefromtext' is unavailable for Oracle.
- `function.st_mlinefromwkb` (Rejected) SQL capability 'function.st_mlinefromwkb' is unavailable for Oracle.
- `function.st_mpointfromtext` (Rejected) SQL capability 'function.st_mpointfromtext' is unavailable for Oracle.
- `function.st_mpointfromwkb` (Rejected) SQL capability 'function.st_mpointfromwkb' is unavailable for Oracle.
- `function.st_mpolyfromtext` (Rejected) SQL capability 'function.st_mpolyfromtext' is unavailable for Oracle.
- `function.st_mpolyfromwkb` (Rejected) SQL capability 'function.st_mpolyfromwkb' is unavailable for Oracle.
- `function.st_multilinestringfromtext` (Rejected) SQL capability 'function.st_multilinestringfromtext' is unavailable for Oracle.
- `function.st_multilinestringfromwkb` (Rejected) SQL capability 'function.st_multilinestringfromwkb' is unavailable for Oracle.
- `function.st_multipointfromtext` (Rejected) SQL capability 'function.st_multipointfromtext' is unavailable for Oracle.
- `function.st_multipointfromwkb` (Rejected) SQL capability 'function.st_multipointfromwkb' is unavailable for Oracle.
- `function.st_multipolygonfromtext` (Rejected) SQL capability 'function.st_multipolygonfromtext' is unavailable for Oracle.
- `function.st_multipolygonfromwkb` (Rejected) SQL capability 'function.st_multipolygonfromwkb' is unavailable for Oracle.
- `function.st_numgeometries` (Rejected) SQL capability 'function.st_numgeometries' is unavailable for Oracle.
- `function.st_numinteriorring` (Rejected) SQL capability 'function.st_numinteriorring' is unavailable for Oracle.
- `function.st_numinteriorrings` (Rejected) SQL capability 'function.st_numinteriorrings' is unavailable for Oracle.
- `function.st_numpoints` (Rejected) SQL capability 'function.st_numpoints' is unavailable for Oracle.
- `function.st_overlaps` (Rejected) SQL capability 'function.st_overlaps' is unavailable for Oracle.
- `function.st_pointatdistance` (Rejected) SQL capability 'function.st_pointatdistance' is unavailable for Oracle.
- `function.st_pointfromgeohash` (Rejected) SQL capability 'function.st_pointfromgeohash' is unavailable for Oracle.
- `function.st_pointfromtext` (Rejected) SQL capability 'function.st_pointfromtext' is unavailable for Oracle.
- `function.st_pointfromwkb` (Rejected) SQL capability 'function.st_pointfromwkb' is unavailable for Oracle.
- `function.st_pointn` (Rejected) SQL capability 'function.st_pointn' is unavailable for Oracle.
- `function.st_polyfromtext` (Rejected) SQL capability 'function.st_polyfromtext' is unavailable for Oracle.
- `function.st_polyfromwkb` (Rejected) SQL capability 'function.st_polyfromwkb' is unavailable for Oracle.
- `function.st_polygonfromtext` (Rejected) SQL capability 'function.st_polygonfromtext' is unavailable for Oracle.
- `function.st_polygonfromwkb` (Rejected) SQL capability 'function.st_polygonfromwkb' is unavailable for Oracle.
- `function.st_simplify` (Rejected) SQL capability 'function.st_simplify' is unavailable for Oracle.
- `function.st_srid` (Rejected) SQL capability 'function.st_srid' is unavailable for Oracle.
- `function.st_startpoint` (Rejected) SQL capability 'function.st_startpoint' is unavailable for Oracle.
- `function.st_swapxy` (Rejected) SQL capability 'function.st_swapxy' is unavailable for Oracle.
- `function.st_symdifference` (Rejected) SQL capability 'function.st_symdifference' is unavailable for Oracle.
- `function.st_touches` (Rejected) SQL capability 'function.st_touches' is unavailable for Oracle.
- `function.st_transform` (Rejected) SQL capability 'function.st_transform' is unavailable for Oracle.
- `function.st_union` (Rejected) SQL capability 'function.st_union' is unavailable for Oracle.
- `function.st_validate` (Rejected) SQL capability 'function.st_validate' is unavailable for Oracle.
- `function.st_within` (Rejected) SQL capability 'function.st_within' is unavailable for Oracle.
- `function.st_x` (Rejected) SQL capability 'function.st_x' is unavailable for Oracle.
- `function.st_y` (Rejected) SQL capability 'function.st_y' is unavailable for Oracle.
- `function.standard_hash` (Supported) Native-only STANDARD_HASH accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.starts_with` (Rejected) SQL capability 'function.starts_with' is unavailable for Oracle.
- `function.statement_digest` (Rejected) SQL capability 'function.statement_digest' is unavailable for Oracle.
- `function.statement_digest_text` (Rejected) SQL capability 'function.statement_digest_text' is unavailable for Oracle.
- `function.statement_timestamp` (Rejected) SQL capability 'function.statement_timestamp' is unavailable for Oracle.
- `function.stats_mode` (Supported) Native-only STATS_MODE accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.std` (Rejected) SQL capability 'function.std' is unavailable for Oracle.
- `function.stddev` (Supported) Native-only STDDEV accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.stddev_pop` (Supported) Native-only STDDEV_POP accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.stddev_samp` (Supported) Native-only STDDEV_SAMP accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.stdev` (Rejected) SQL capability 'function.stdev' is unavailable for Oracle.
- `function.stdevp` (Rejected) SQL capability 'function.stdevp' is unavailable for Oracle.
- `function.str_to_date` (Rejected) SQL capability 'function.str_to_date' is unavailable for Oracle.
- `function.strcmp` (Rejected) SQL capability 'function.strcmp' is unavailable for Oracle.
- `function.strftime` (Rejected) SQL capability 'function.strftime' is unavailable for Oracle.
- `function.string_escape` (Rejected) SQL capability 'function.string_escape' is unavailable for Oracle.
- `function.string_to_array` (Rejected) SQL capability 'function.string_to_array' is unavailable for Oracle.
- `function.strip` (Rejected) SQL capability 'function.strip' is unavailable for Oracle.
- `function.stuff` (Rejected) SQL capability 'function.stuff' is unavailable for Oracle.
- `function.subdate` (Rejected) SQL capability 'function.subdate' is unavailable for Oracle.
- `function.substr` (Supported) Native-only SUBSTR accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.substr2` (Supported) Native-only SUBSTR2 accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.substr4` (Supported) Native-only SUBSTR4 accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.substrb` (Supported) Native-only SUBSTRB accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.substrc` (Supported) Native-only SUBSTRC accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.substring` (Rejected) SQL capability 'function.substring' is unavailable for Oracle.
- `function.substring_index` (Rejected) SQL capability 'function.substring_index' is unavailable for Oracle.
- `function.subtime` (Rejected) SQL capability 'function.subtime' is unavailable for Oracle.
- `function.subtype` (Rejected) SQL capability 'function.subtype' is unavailable for Oracle.
- `function.sum` (Supported) Core models SUM as a Aggregate function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.sys_context` (Supported) Native-only SYS_CONTEXT accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.sys_extract_utc` (Supported) Native-only SYS_EXTRACT_UTC accepts 1 argument(s). Types and semantics follow the server.
- `function.sys_guid` (Supported) Native-only SYS_GUID accepts 0 argument(s). Types and semantics follow the server.
- `function.system_user` (Rejected) SQL capability 'function.system_user' is unavailable for Oracle.
- `function.tan` (Supported) Core models TAN as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.tand` (Rejected) SQL capability 'function.tand' is unavailable for Oracle.
- `function.tanh` (Supported) Native-only TANH accepts 1 argument(s). Types and semantics follow the server.
- `function.text` (Rejected) SQL capability 'function.text' is unavailable for Oracle.
- `function.text_larger` (Rejected) SQL capability 'function.text_larger' is unavailable for Oracle.
- `function.text_smaller` (Rejected) SQL capability 'function.text_smaller' is unavailable for Oracle.
- `function.textlen` (Rejected) SQL capability 'function.textlen' is unavailable for Oracle.
- `function.time` (Rejected) SQL capability 'function.time' is unavailable for Oracle.
- `function.time_format` (Rejected) SQL capability 'function.time_format' is unavailable for Oracle.
- `function.time_larger` (Rejected) SQL capability 'function.time_larger' is unavailable for Oracle.
- `function.time_smaller` (Rejected) SQL capability 'function.time_smaller' is unavailable for Oracle.
- `function.time_to_sec` (Rejected) SQL capability 'function.time_to_sec' is unavailable for Oracle.
- `function.timediff` (Rejected) SQL capability 'function.timediff' is unavailable for Oracle.
- `function.timeofday` (Rejected) SQL capability 'function.timeofday' is unavailable for Oracle.
- `function.timestamp` (Rejected) SQL capability 'function.timestamp' is unavailable for Oracle.
- `function.timestamp_larger` (Rejected) SQL capability 'function.timestamp_larger' is unavailable for Oracle.
- `function.timestamp_smaller` (Rejected) SQL capability 'function.timestamp_smaller' is unavailable for Oracle.
- `function.timestamptz` (Rejected) SQL capability 'function.timestamptz' is unavailable for Oracle.
- `function.timestamptz_larger` (Rejected) SQL capability 'function.timestamptz_larger' is unavailable for Oracle.
- `function.timestamptz_smaller` (Rejected) SQL capability 'function.timestamptz_smaller' is unavailable for Oracle.
- `function.timetz_larger` (Rejected) SQL capability 'function.timetz_larger' is unavailable for Oracle.
- `function.timetz_smaller` (Rejected) SQL capability 'function.timetz_smaller' is unavailable for Oracle.
- `function.timezone` (Rejected) SQL capability 'function.timezone' is unavailable for Oracle.
- `function.to_ascii` (Rejected) SQL capability 'function.to_ascii' is unavailable for Oracle.
- `function.to_base64` (Rejected) SQL capability 'function.to_base64' is unavailable for Oracle.
- `function.to_bin` (Rejected) SQL capability 'function.to_bin' is unavailable for Oracle.
- `function.to_binary_double` (Supported) Native-only TO_BINARY_DOUBLE accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.to_binary_float` (Supported) Native-only TO_BINARY_FLOAT accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.to_blob` (Supported) Native-only TO_BLOB accepts 1 argument(s). Types and semantics follow the server.
- `function.to_boolean` (Rejected) SQL capability 'function.to_boolean' requires the tested Oracle 23.26+ profile.
- `function.to_char` (Supported) Native-only TO_CHAR accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.to_clob` (Supported) Native-only TO_CLOB accepts 1 argument(s). Types and semantics follow the server.
- `function.to_days` (Rejected) SQL capability 'function.to_days' is unavailable for Oracle.
- `function.to_dsinterval` (Supported) Native-only TO_DSINTERVAL accepts 1 argument(s). Types and semantics follow the server.
- `function.to_hex` (Rejected) SQL capability 'function.to_hex' is unavailable for Oracle.
- `function.to_json` (Rejected) SQL capability 'function.to_json' is unavailable for Oracle.
- `function.to_jsonb` (Rejected) SQL capability 'function.to_jsonb' is unavailable for Oracle.
- `function.to_multi_byte` (Supported) Native-only TO_MULTI_BYTE accepts 1 argument(s). Types and semantics follow the server.
- `function.to_nchar` (Supported) Native-only TO_NCHAR accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.to_nclob` (Supported) Native-only TO_NCLOB accepts 1 argument(s). Types and semantics follow the server.
- `function.to_number` (Supported) Native-only TO_NUMBER accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.to_oct` (Rejected) SQL capability 'function.to_oct' is unavailable for Oracle.
- `function.to_regclass` (Rejected) SQL capability 'function.to_regclass' is unavailable for Oracle.
- `function.to_regcollation` (Rejected) SQL capability 'function.to_regcollation' is unavailable for Oracle.
- `function.to_regnamespace` (Rejected) SQL capability 'function.to_regnamespace' is unavailable for Oracle.
- `function.to_regoper` (Rejected) SQL capability 'function.to_regoper' is unavailable for Oracle.
- `function.to_regoperator` (Rejected) SQL capability 'function.to_regoperator' is unavailable for Oracle.
- `function.to_regproc` (Rejected) SQL capability 'function.to_regproc' is unavailable for Oracle.
- `function.to_regprocedure` (Rejected) SQL capability 'function.to_regprocedure' is unavailable for Oracle.
- `function.to_regrole` (Rejected) SQL capability 'function.to_regrole' is unavailable for Oracle.
- `function.to_regtype` (Rejected) SQL capability 'function.to_regtype' is unavailable for Oracle.
- `function.to_regtypemod` (Rejected) SQL capability 'function.to_regtypemod' is unavailable for Oracle.
- `function.to_seconds` (Rejected) SQL capability 'function.to_seconds' is unavailable for Oracle.
- `function.to_single_byte` (Supported) Native-only TO_SINGLE_BYTE accepts 1 argument(s). Types and semantics follow the server.
- `function.to_timestamp` (Supported) Native-only TO_TIMESTAMP accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.to_timestamp_tz` (Supported) Native-only TO_TIMESTAMP_TZ accepts 1 to 3 argument(s). Types and semantics follow the server.
- `function.to_tsquery` (Rejected) SQL capability 'function.to_tsquery' is unavailable for Oracle.
- `function.to_tsvector` (Rejected) SQL capability 'function.to_tsvector' is unavailable for Oracle.
- `function.to_utc_timestamp_tz` (Supported) Native-only TO_UTC_TIMESTAMP_TZ accepts 1 argument(s). Types and semantics follow the server.
- `function.to_yminterval` (Supported) Native-only TO_YMINTERVAL accepts 1 argument(s). Types and semantics follow the server.
- `function.total` (Rejected) SQL capability 'function.total' is unavailable for Oracle.
- `function.total_changes` (Rejected) SQL capability 'function.total_changes' is unavailable for Oracle.
- `function.totalorder` (Rejected) SQL capability 'function.totalorder' is unavailable for Oracle.
- `function.transaction_timestamp` (Rejected) SQL capability 'function.transaction_timestamp' is unavailable for Oracle.
- `function.translate` (Supported) Native-only TRANSLATE accepts 3 argument(s). Types and semantics follow the server.
- `function.trim` (Supported) Core models TRIM as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.trim_array` (Rejected) SQL capability 'function.trim_array' is unavailable for Oracle.
- `function.trim_scale` (Rejected) SQL capability 'function.trim_scale' is unavailable for Oracle.
- `function.trunc` (Supported) Native-only TRUNC accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.ts_delete` (Rejected) SQL capability 'function.ts_delete' is unavailable for Oracle.
- `function.ts_headline` (Rejected) SQL capability 'function.ts_headline' is unavailable for Oracle.
- `function.ts_rank` (Rejected) SQL capability 'function.ts_rank' is unavailable for Oracle.
- `function.ts_rank_cd` (Rejected) SQL capability 'function.ts_rank_cd' is unavailable for Oracle.
- `function.tsmultirange` (Rejected) SQL capability 'function.tsmultirange' is unavailable for Oracle.
- `function.tsquery_phrase` (Rejected) SQL capability 'function.tsquery_phrase' is unavailable for Oracle.
- `function.tsrange` (Rejected) SQL capability 'function.tsrange' is unavailable for Oracle.
- `function.tsrange_subdiff` (Rejected) SQL capability 'function.tsrange_subdiff' is unavailable for Oracle.
- `function.tstzmultirange` (Rejected) SQL capability 'function.tstzmultirange' is unavailable for Oracle.
- `function.tstzrange` (Rejected) SQL capability 'function.tstzrange' is unavailable for Oracle.
- `function.tstzrange_subdiff` (Rejected) SQL capability 'function.tstzrange_subdiff' is unavailable for Oracle.
- `function.tsvector_to_array` (Rejected) SQL capability 'function.tsvector_to_array' is unavailable for Oracle.
- `function.txid_current_snapshot` (Rejected) SQL capability 'function.txid_current_snapshot' is unavailable for Oracle.
- `function.txid_snapshot_xmax` (Rejected) SQL capability 'function.txid_snapshot_xmax' is unavailable for Oracle.
- `function.txid_snapshot_xmin` (Rejected) SQL capability 'function.txid_snapshot_xmin' is unavailable for Oracle.
- `function.txid_visible_in_snapshot` (Rejected) SQL capability 'function.txid_visible_in_snapshot' is unavailable for Oracle.
- `function.typeof` (Rejected) SQL capability 'function.typeof' is unavailable for Oracle.
- `function.tz_offset` (Supported) Native-only TZ_OFFSET accepts 1 argument(s). Types and semantics follow the server.
- `function.ucase` (Rejected) SQL capability 'function.ucase' is unavailable for Oracle.
- `function.uncompress` (Rejected) SQL capability 'function.uncompress' is unavailable for Oracle.
- `function.uncompressed_length` (Rejected) SQL capability 'function.uncompressed_length' is unavailable for Oracle.
- `function.unhex` (Rejected) SQL capability 'function.unhex' is unavailable for Oracle.
- `function.unicode` (Rejected) SQL capability 'function.unicode' is unavailable for Oracle.
- `function.unicode_assigned` (Rejected) SQL capability 'function.unicode_assigned' is unavailable for Oracle.
- `function.unicode_char` (Rejected) SQL capability 'function.unicode_char' is unavailable for Oracle.
- `function.unicode_val` (Rejected) SQL capability 'function.unicode_val' is unavailable for Oracle.
- `function.unicode_version` (Rejected) SQL capability 'function.unicode_version' is unavailable for Oracle.
- `function.unistr` (Supported) Native-only UNISTR accepts 1 argument(s). Types and semantics follow the server.
- `function.unistr_quote` (Rejected) SQL capability 'function.unistr_quote' is unavailable for Oracle.
- `function.unix_timestamp` (Rejected) SQL capability 'function.unix_timestamp' is unavailable for Oracle.
- `function.unixepoch` (Rejected) SQL capability 'function.unixepoch' is unavailable for Oracle.
- `function.unlikely` (Rejected) SQL capability 'function.unlikely' is unavailable for Oracle.
- `function.updatexml` (Rejected) SQL capability 'function.updatexml' is unavailable for Oracle.
- `function.upper` (Supported) Core models UPPER as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.upper_inc` (Rejected) SQL capability 'function.upper_inc' is unavailable for Oracle.
- `function.upper_inf` (Rejected) SQL capability 'function.upper_inf' is unavailable for Oracle.
- `function.userenv` (Supported) Native-only USERENV accepts 1 argument(s). Types and semantics follow the server.
- `function.uuid` (Rejected) SQL capability 'function.uuid' requires the tested Oracle 23.26+ profile.
- `function.uuid_extract_timestamp` (Rejected) SQL capability 'function.uuid_extract_timestamp' is unavailable for Oracle.
- `function.uuid_extract_version` (Rejected) SQL capability 'function.uuid_extract_version' is unavailable for Oracle.
- `function.uuid_short` (Rejected) SQL capability 'function.uuid_short' is unavailable for Oracle.
- `function.uuid_to_bin` (Rejected) SQL capability 'function.uuid_to_bin' is unavailable for Oracle.
- `function.uuid_to_char` (Rejected) SQL capability 'function.uuid_to_char' is unavailable for Oracle.
- `function.uuid_to_raw` (Rejected) SQL capability 'function.uuid_to_raw' requires the tested Oracle 23.26+ profile.
- `function.validate_password_strength` (Rejected) SQL capability 'function.validate_password_strength' is unavailable for Oracle.
- `function.var` (Rejected) SQL capability 'function.var' is unavailable for Oracle.
- `function.var_pop` (Supported) Native-only VAR_POP accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.var_samp` (Supported) Native-only VAR_SAMP accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.variance` (Supported) Native-only VARIANCE accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.varp` (Rejected) SQL capability 'function.varp' is unavailable for Oracle.
- `function.vector` (Rejected) SQL capability 'function.vector' requires the tested Oracle 23.26+ profile.
- `function.vector_dimension_count` (Rejected) SQL capability 'function.vector_dimension_count' requires the tested Oracle 23.26+ profile.
- `function.vector_dimension_format` (Rejected) SQL capability 'function.vector_dimension_format' requires the tested Oracle 23.26+ profile.
- `function.vector_distance` (Rejected) SQL capability 'function.vector_distance' requires the tested Oracle 23.26+ profile.
- `function.vector_norm` (Rejected) SQL capability 'function.vector_norm' requires the tested Oracle 23.26+ profile.
- `function.vector_serialize` (Rejected) SQL capability 'function.vector_serialize' requires the tested Oracle 23.26+ profile.
- `function.version` (Rejected) SQL capability 'function.version' is unavailable for Oracle.
- `function.vsize` (Supported) Native-only VSIZE accepts 1 argument(s). Types and semantics follow the server.
- `function.websearch_to_tsquery` (Rejected) SQL capability 'function.websearch_to_tsquery' is unavailable for Oracle.
- `function.weekday` (Rejected) SQL capability 'function.weekday' is unavailable for Oracle.
- `function.weekofyear` (Rejected) SQL capability 'function.weekofyear' is unavailable for Oracle.
- `function.width` (Rejected) SQL capability 'function.width' is unavailable for Oracle.
- `function.width_bucket` (Supported) Native-only WIDTH_BUCKET accepts 4 argument(s). Types and semantics follow the server.
- `function.xid` (Rejected) SQL capability 'function.xid' is unavailable for Oracle.
- `function.xid8_larger` (Rejected) SQL capability 'function.xid8_larger' is unavailable for Oracle.
- `function.xid8_smaller` (Rejected) SQL capability 'function.xid8_smaller' is unavailable for Oracle.
- `function.xml` (Rejected) SQL capability 'function.xml' is unavailable for Oracle.
- `function.xml_is_well_formed` (Rejected) SQL capability 'function.xml_is_well_formed' is unavailable for Oracle.
- `function.xml_is_well_formed_content` (Rejected) SQL capability 'function.xml_is_well_formed_content' is unavailable for Oracle.
- `function.xml_is_well_formed_document` (Rejected) SQL capability 'function.xml_is_well_formed_document' is unavailable for Oracle.
- `function.xmlagg` (Rejected) SQL capability 'function.xmlagg' is unavailable for Oracle.
- `function.xmlcdata` (Supported) Native-only XMLCDATA accepts 1 argument(s). Types and semantics follow the server.
- `function.xmlcomment` (Supported) Native-only XMLCOMMENT accepts 1 argument(s). Types and semantics follow the server.
- `function.xmlconcat` (Supported) Native-only XMLCONCAT accepts at least 1 argument(s). Types and semantics follow the server.
- `function.xmltext` (Rejected) SQL capability 'function.xmltext' is unavailable for Oracle.
- `function.xpath` (Rejected) SQL capability 'function.xpath' is unavailable for Oracle.
- `function.xpath_exists` (Rejected) SQL capability 'function.xpath_exists' is unavailable for Oracle.
- `function.yearweek` (Rejected) SQL capability 'function.yearweek' is unavailable for Oracle.
- `function.zeroblob` (Rejected) SQL capability 'function.zeroblob' is unavailable for Oracle.
- `join.full` (Translated) FULL JOIN follows provider capability rules.
- `join.natural` (Translated) NATURAL JOIN implicit common-column semantics are preserved natively; Core does not invent or expand the schema-dependent predicate.
- `join.right` (Translated) RIGHT JOIN follows provider capability rules.
- `join.using` (Translated) Named-column JOIN ... USING is represented explicitly in the Core AST and emitted natively for PostgreSQL, MySQL, SQLite, Oracle, and Firebird.
- `json.extract` (Rejected) Portable JSON extraction is provider-gated.
- `json.operator.mysql_arrow` (Rejected) MySQL JSON -> source spelling is not valid for this provider.
- `json.operator.mysql_unquoted_arrow` (Rejected) MySQL 5.7.13+ source and target profiles preserve native JSON_UNQUOTE(JSON_EXTRACT(column, constant path)) text semantics; cross-provider lowering remains rejected.
- `json.operator.postgres_arrow` (Rejected) PostgreSQL JSON -> / ->> are provider-native typed operators and remain fail-closed for cross-provider targets.
- `json.path.array_index_extract` (Rejected) Array-index JSON extraction has no declared target contract for this provider.
- `json.path.simple` (Translated) Portable JSON paths require constant paths beginning at $. Simple property chains remain portable wherever the enclosing JSON operation is supported.
- `json.set` (Rejected) Portable JSON mutation is provider-gated. Array-index mutation remains fail-closed because missing/out-of-range update semantics differ across providers.
- `numeric.decimal_extended` (Translated) Extended exact decimal values use the provider exact-numeric contract.
- `operator.ilike` (Rejected) Core preserves PostgreSQL ILIKE only for PostgreSQL targets.
- `operator.is_distinct_from` (Translated) Oracle uses a CASE-based null-safe comparison built from ordinary target equality and IS NULL semantics. The lowering is allowed only for repeatable scalar operands so Core never duplicates volatile/subquery evaluation.
- `ordering.nulls` (Supported) NULLS FIRST/LAST is emitted natively.
- `ordering.ordinal` (Translated) Statement ORDER BY output positions are typed ordinals.
- `parameter.unbound` (Rejected) Unbound SQL parameters are rejected.
- `provider.source_profile` (Supported) Raw SQL compilation accepts a separate optional source runtime profile for session-dependent and version-dependent source semantics. The source profile provider must match the parsed source dialect and never authorizes target capabilities. MySQL source || is resolved as concatenation only when PIPES_AS_CONCAT or ANSI is explicitly declared; MySQL double-quoted identifiers are accepted only when ANSI_QUOTES or ANSI is explicitly declared. MySQL backslash-containing single-quoted strings and quoted identifiers use ordinary-character semantics only when NO_BACKSLASH_ESCAPES is explicitly declared; ANSI does not imply NO_BACKSLASH_ESCAPES. Under NO_BACKSLASH_ESCAPES, raw MySQL LIKE is accepted only when the source declares an explicit single-character ESCAPE clause; omitting that contract remains fail-closed rather than guessing pattern escape semantics. Raw SQL Server || source spelling remains fail-closed, including SQL Server 2025, until the Core source parser has an explicit T-SQL 17.x precedence/grammar contract. Raw SQLite RIGHT/FULL OUTER JOIN requires source ServerVersion 3.39+, raw SQLite ON CONFLICT UPSERT requires source ServerVersion 3.24+, raw SQLite RETURNING requires source ServerVersion 3.35+, and portable multi-row Firebird DSQL RETURNING requires source ServerVersion 5.0+. Absent or unrelated modes and versions remain fail-closed rather than guessing runtime semantics.
- `provider.target_profile` (Supported) Core accepts optional target runtime metadata including server version, compatibility level, session modes, and session settings. Undeclared target-profile-dependent capabilities remain fail-closed; SQL Server REGEXP_LIKE is enabled only by a declared target profile at compatibility level 170+, SQL Server canonical string concatenation requires runtime proof (ServerVersion 17.x with compatibility level 170+ emits native ||; ServerVersion 14.x+ or an explicit CONCAT_NULL_YIELDS_NULL=ON contract uses +), SQLite RIGHT/FULL OUTER JOIN requires ServerVersion 3.39+, SQLite deterministic ON CONFLICT UPSERT requires ServerVersion 3.24+, SQLite DML RETURNING requires ServerVersion 3.35+, portable multi-row Firebird DSQL RETURNING requires ServerVersion 5.0+, and conditional MySQL assured ON DUPLICATE KEY UPDATE lowering requires ServerVersion 8.0.19+ so Core can use proposed-row aliases instead of deprecated VALUES(column).
- `provider.unique_key_metadata` (Supported) Provider metadata readers inventory PRIMARY and UNIQUE conflict sources across PostgreSQL, MySQL, SQLite, SQL Server, Oracle, and Firebird. Simple enforced full-column keys are distinguishable from partial, expression/computed, prefix, disabled/invalid, or otherwise richer key shapes, and richer enforced keys remain visible instead of being filtered out. This metadata is an assurance prerequisite only; it does not by itself authorize a SQL lowering.
- `regex.match` (Translated) REGEXP_LIKE semantics are translated to provider-native regex syntax.
- `select.apply_join` (Rejected) Oracle APPLY requires explicit ServerVersion 12.1+.
- `select.basic` (Translated) SELECT/WHERE/GROUP BY/HAVING/ORDER BY and JOIN are represented structurally.
- `select.cte_definition_local` (Rejected) Oracle does not support nesting a WITH clause inside another WITH query block in the Core target profile, so CTE-definition-local WITH fails closed.
- `select.cte_derived` (Rejected) Nested CTE form remains fail-closed.
- `select.cte_scalar_root` (Rejected) Nested CTE form remains fail-closed.
- `select.cte_scope` (Rejected) For PostgreSQL, MySQL, and SQLite scalar/EXISTS root CTE set queries, Core preserves correlated outer scope for outer ORDER BY/LIMIT/OFFSET when ORDER BY references only combined output names or output ordinals. Richer set-result ORDER BY expressions remain fail-closed because removing the generated _set wrapper is not yet proven scope- and ordering-equivalent for those expressions. Provider-specific nested-WITH support is declared separately by select.cte_derived, select.cte_set_branch, select.cte_scalar_root, and select.cte_definition_local.
- `select.cte_set` (Translated) Root CTEs and set operations are represented structurally.
- `select.cte_set_branch` (Rejected) Nested CTE form remains fail-closed.
- `select.distinct_on` (Rejected) PostgreSQL first-row-per-group DISTINCT ON semantics have no proven cross-provider lowering and remain fail-closed.
- `select.fetch_percent` (Supported) Oracle 12.1+ FETCH ... PERCENT is represented as a typed non-negative decimal percentage and emitted natively. The current proven source subset accepts numeric literals; general numeric expressions remain fail-closed.
- `select.fetch_with_ties` (Supported) Oracle 12.1+ FETCH ... WITH TIES is represented explicitly in the canonical Query, requires ORDER BY, and is emitted natively. An explicitly declared target older than 12.1 is rejected.
- `select.lateral_derived` (Rejected) Oracle LATERAL inline views require explicit target ServerVersion 12.1+; undeclared runtime versions remain fail-closed.
- `select.pivot` (Supported) Native, single-measure table rotation with a fixed IN list.
- `select.recursive_cte` (Rejected) SQL capability 'select.recursive_cte' remains fail-closed for Oracle because its recursive CTE syntax is not the modeled WITH RECURSIVE contract.
- `select.row_limit` (Translated) Structured Core row-count limits are translated to provider-native target syntax. Raw LIMIT spelling is accepted only for PostgreSQL, MySQL, and SQLite source dialects. PostgreSQL LIMIT ALL is canonicalized to no row-count limit, including LIMIT ALL OFFSET n where only the offset remains; MySQL and SQLite reject LIMIT ALL. MySQL and SQLite additionally accept native LIMIT offset,row_count and canonicalize the first integer to OFFSET and the second to LIMIT; PostgreSQL comma-form LIMIT is rejected. Raw bare OFFSET remains valid PostgreSQL syntax; MySQL and SQLite accept OFFSET only after LIMIT, and comma-form LIMIT cannot be combined with a separate OFFSET clause. PostgreSQL, Oracle, and Firebird raw source may use the modeled SQL-standard integer OFFSET ... ROW(S) and FETCH FIRST/NEXT ... ROW(S) ONLY forms, including FETCH without OFFSET; PostgreSQL may omit ROW/ROWS after OFFSET and may omit the FETCH count, which canonicalizes to one row. Explicit LIMIT and FETCH clauses remain mutually exclusive at the raw source boundary, including LIMIT ALL, matching PostgreSQL's alternative-syntax grammar. SQL Server raw OFFSET/FETCH requires statement-level ORDER BY, FETCH requires a preceding OFFSET, and TOP cannot share the same query scope. Oracle FETCH ... PERCENT is modeled separately by select.fetch_percent as a typed native percentage; percentage expressions beyond numeric literals and non-integer row-count expressions remain fail-closed. FETCH ... WITH TIES is modeled separately by select.fetch_with_ties because its result cardinality can exceed the FETCH count.
- `select.singleton` (Translated) SELECT without FROM preserves singleton-row semantics.
- `select.tablesample` (Supported) Native base-table sampling with a literal size. Oracle uses SAMPLE. MySQL requires HeatWave.
- `select.unpivot` (Supported) Native, single-measure table rotation with a fixed IN list.
- `set.except_all` (Rejected) Oracle 21c+ MINUS ALL / EXCEPT ALL requires target ServerVersion 21.0+ and NLS_SORT=BINARY. Canonical lowering preserves duplicate and NULL cardinalities without guessing collation equivalence.
- `set.intersect_all` (Rejected) Oracle 21c+ INTERSECT ALL requires target ServerVersion 21.0+ and NLS_SORT=BINARY; source and target profiles are independently validated.
- `temporal.current_keywords` (Translated) CURRENT_DATE/TIME/TIMESTAMP use provider translation where required.
- `temporal.date_arithmetic` (Translated) Date-add units DAY, WEEK, MONTH, QUARTER, YEAR, HOUR, MINUTE, and SECOND are typed in the closed F# AST. PostgreSQL, MySQL, SQL Server, and Firebird have declared lowering for all eight units. Oracle and SQLite currently admit DAY, WEEK, HOUR, MINUTE, and SECOND only; MONTH, QUARTER, and YEAR remain fail-closed because Oracle YEAR-TO-MONTH interval arithmetic can reject invalid rollover dates while SQLite defaults to ceiling rollover and its semantics-preserving floor modifier requires a separately proven SQLite 3.46+ target profile. Raw source grammar includes SQL Server/Firebird DATEADD, MySQL TIMESTAMPADD, SQL Server DATEPART, PostgreSQL DATE_PART, and the existing DATEDIFF families. Cross-provider non-DAY date difference remains fail-closed because provider boundary-counting semantics are not proven equivalent.
- `temporal.date_format` (Translated) Date formatting uses declared provider lowering.
- `temporal.date_only` (Rejected) MySQL DATE(expr) cross-dialect lowering remains fail-closed because untyped string coercion semantics are not proven equivalent.
- `temporal.date_part.clock` (Rejected) HOUR, MINUTE, and SECOND are represented canonically. PostgreSQL, MySQL, SQL Server, SQLite, and Firebird have declared target lowering; Firebird uses native EXTRACT with a TIME cast to preserve clock values up to native fractional-second precision. Oracle remains target-gated until operand temporal-type semantics are proven.
- `temporal.date_part.day_of_year` (Supported) PostgreSQL DOY is one-based (1..366); Firebird YEARDAY is zero-based (0..365). Firebird/PostgreSQL cross-targets use bounded SMALLINT +1/-1, while MySQL DAYOFYEAR, SQLite integer-cast STRFTIME('%j') and SQL Server DATEPART(DAYOFYEAR, CAST(value AS DATE)) preserve the source meaning (subtracting one for YEARDAY). Oracle uses TO_NUMBER(TO_CHAR(CAST(value AS DATE), 'DDD', 'NLS_CALENDAR=Gregorian')), subtracting one for YEARDAY. The date operand is emitted once; source grammar remains unchanged.
- `temporal.date_part.iso_week` (Supported) PostgreSQL and Firebird EXTRACT(WEEK), PostgreSQL DATE_PART('week', value), and SQL Server DATEPART(ISO_WEEK/ISOWK/ISOWW, value) use ISO-8601 Monday-first weeks 1..53. MySQL target emits WEEK(date,3), never session-default WEEK; SQLite derives the ordinal week number from the ISO week's Thursday via integer CAST and division, without SQLite 3.46+ %V. SQL Server target uses DATEPART(ISO_WEEK, CAST(value AS DATE)), independent of DATEFIRST for date-valued operands. Oracle target uses TO_NUMBER(TO_CHAR(CAST(value AS DATE), 'IW')) for date-valued operands. Session-dependent SQL Server DATEPART(WEEK/WK/WW), unproven WEEK source functions and other source EXTRACT(WEEK) spellings remain rejected.
- `temporal.date_part.iso_weekday` (Supported) PostgreSQL ISODOW counts Monday=1 through Sunday=7. MySQL WEEKDAY is Monday=0 and lowers with +1; SQLite STRFTIME('%w') is Sunday=0 and lowers with integer modulo +1; Firebird WEEKDAY is Sunday=0 and lowers with MOD(WEEKDAY+6,7)+1 as SMALLINT. SQL Server derives Monday-one numbering from DATEDIFF against 1900-01-01 using normalized modulo, independent of DATEFIRST. Oracle derives Monday-one numbering from Gregorian TRUNC and normalized MOD against DATE '1900-01-01'. Non-PostgreSQL ISODOW source syntax remains rejected.
- `temporal.date_part.iso_year` (Supported) PostgreSQL ISOYEAR is the ISO-8601 week-year, which can differ from calendar YEAR near New Year. MySQL uses YEARWEEK(date,3) DIV 100; SQLite derives the year from the week's Thursday with DATE(...,'-3 days','weekday 4') and casts STRFTIME('%Y') to integer without requiring SQLite 3.46. SQL Server 16.0+ with an explicit target profile derives the Thursday via DATEADD(day,3,DATETRUNC(iso_week,CAST(value AS DATE))); date-valued operands preserve ISO year independently of DATEFIRST. Firebird 5.0+ with an explicit target profile derives the Thursday via nonnegative day offsets from Monday 0001-01-01, integer division by seven, and DATEADD. Oracle uses EXTRACT(YEAR FROM (TRUNC(CAST(value AS DATE),'IW') + 3)) for date-valued operands independent of NLS_CALENDAR. These lowerings emit the date operand once. Missing or older SQL Server and Firebird profiles and non-PostgreSQL ISOYEAR source syntax remain rejected.
- `temporal.date_part.postgres_extended` (Rejected) PostgreSQL-native EXTRACT includes DOW, DOY, ISODOW, ISOYEAR, WEEK, EPOCH, CENTURY, DECADE, MILLENNIUM, JULIAN, MILLISECONDS, MICROSECONDS, TIMEZONE, TIMEZONE_HOUR, and TIMEZONE_MINUTE. Firebird has separately proven WEEK, DOW, ISODOW, DOY and versioned ISOYEAR mappings; MySQL/SQLite have separate WEEK, ISODOW and ISOYEAR target mappings; this aggregate stays rejected outside PostgreSQL because other extended fields have no proven lowering.
- `temporal.date_part.quarter` (Supported) QUARTER is represented canonically. PostgreSQL emits native EXTRACT; MySQL and SQL Server use native quarter/datepart semantics; SQLite derives it from the numeric month; Firebird derives it from EXTRACT(MONTH) with integer arithmetic and a SMALLINT cast (no Firebird 5 dependency). Oracle uses CEIL(EXTRACT(MONTH FROM CAST(value AS DATE)) / 3) for date-valued operands, independent of NLS_CALENDAR; Oracle source EXTRACT(QUARTER) remains rejected.
- `temporal.date_part.sunday_zero_weekday` (Supported) PostgreSQL DOW and Firebird native WEEKDAY number Sunday=0 through Saturday=6. MySQL DAYOFWEEK is Sunday=1 and lowers with -1; SQLite STRFTIME('%w') is Sunday=0 but needs an INTEGER cast. SQL Server derives Sunday-zero numbering from DATEDIFF against 1900-01-07 using normalized modulo. Oracle derives Sunday-zero numbering from Gregorian TRUNC and normalized MOD against DATE '1900-01-07'. MySQL/Oracle source EXTRACT(DOW ...) remains invalid.
- `temporal.formatted_parse` (Translated) Formatted parse uses declared provider lowering.
- `temporal.offset_timestamp` (Translated) Offset timestamps use the provider declared representation.
- `temporal.standalone_time` (Rejected) Standalone TIME follows provider type capability.
- `temporal.typed_literals` (Translated) Structured Core DATE, TIME, and TIMESTAMP values are represented as typed temporal values and bound as provider parameters. Raw typed-literal spelling is source-profiled before AST canonicalization: PostgreSQL accepts DATE, TIME, TIMESTAMP, TIMESTAMP WITH TIME ZONE, and TIMESTAMP WITHOUT TIME ZONE; TIME WITH TIME ZONE remains fail-closed because the Core scalar model has no offset-time representation. MySQL accepts the basic forms (DATE/TIME/TIMESTAMP) but not WITH/WITHOUT TIME ZONE qualifiers; SQLite rejects ANSI typed-literal spelling; Oracle accepts DATE and TIMESTAMP basic spelling but not standalone TIME or the Core TIMESTAMP WITH/WITHOUT TIME ZONE spelling; Firebird accepts basic DATE/TIME/TIMESTAMP spelling, with zone information carried inside the literal value rather than a WITH/WITHOUT TIME ZONE type qualifier; SQL Server rejects ANSI typed-literal spelling and uses string values with CAST/CONVERT instead.
- `transaction.savepoint` (Supported) Static savepoint analysis with provider-specific transaction boundaries. SQL Server uses SAVE TRANSACTION.
- `window.basic` (Translated) OVER with PARTITION BY and ORDER BY is represented structurally.
- `window.exclude` (Rejected) Oracle 21+ native EXCLUDE CURRENT ROW/GROUP/TIES/NO OTHERS requires explicit source and target profiles; cross-provider lowering remains rejected.
- `window.frame` (Translated) ROWS/RANGE frames are represented structurally.
- `window.groups` (Rejected) SQL capabilities 'window.groups' and 'window.exclude' require explicit Oracle target ServerVersion 21.0+ for native peer frames.
- `window.null_treatment` (Rejected) SQL capability 'window.null_treatment' requires an explicit target profile for Oracle ServerVersion 12.1+.
- `window.null_treatment.first_last` (Rejected) SQL capability 'window.null_treatment' requires an explicit target profile for Oracle ServerVersion 12.1+.
- `window.null_treatment.ignore` (Rejected) SQL capability 'window.null_treatment' requires an explicit target profile for Oracle ServerVersion 12.1+.
- `window.range_offset` (Supported) Core permits numeric RANGE offsets except on SQL Server. Frame and ordering validation still apply.

## Postgres

- `aggregate.filtered_count` (Supported) FILTER COUNT follows native expression.filter target capability and its provider/version proof.
- `aggregate.filtered_distinct_count` (Supported) FILTER DISTINCT COUNT follows the native expression.filter capability and its explicit provider/version proof.
- `aggregate.string` (Translated) String aggregation lowers to provider-native syntax.
- `aggregate.string.dynamic_separator` (Rejected) Dynamic aggregate separators remain fail-closed.
- `aggregate.string.ordering` (Supported) PostgreSQL STRING_AGG supports inline ORDER BY.
- `ddl.truncate_table` (Supported) Destructive same-provider TRUNCATE TABLE requires one qualified table and independent live validation.
- `dml.advanced` (Rejected) Portable column-only DML RETURNING is tracked separately by dml.returning_output, deterministic explicit-target INSERT conflict handling by dml.upsert_merge, and metadata-assured single-row SQL Server MERGE by dml.merge.single_row. general MERGE with multi-row/table/query sources, Oracle MERGE, cross-provider MERGE lowering, MySQL any-unique-key ON DUPLICATE KEY lowering without a sole-enforced-key equivalence proof, and conflict-update predicates/functions/subqueries remain outside the proven contract.
- `dml.basic` (Translated) INSERT VALUES, UPDATE, and DELETE use the structured DML path.
- `dml.conflict_do_nothing_any` (Translated) Targetless ON CONFLICT DO NOTHING is preserved natively for PostgreSQL. Because omitting a conflict target depends on the provider's complete native conflict domain, compilation requires source and target providers to be identical; cross-provider lowering remains fail-closed.
- `dml.delete.using` (Translated) PostgreSQL DELETE ... USING is represented structurally and emitted natively. The proven joined-delete target-row contract can cross-lower with SQL Server and Oracle 26+.
- `dml.insert_implicit_columns` (Supported) INSERT INTO table VALUES (...) and INSERT INTO table SELECT ... without an explicit target-column list are preserved only for same-provider native compilation. Core validates uniform implicit VALUES row width but does not guess target-table column order or source/target width for implicit INSERT ... SELECT, leaving the native provider to validate its own schema contract. Cross-provider translation and conflict handling without explicit target columns remain fail-closed.
- `dml.insert_select` (Translated) INSERT SELECT is supported for statically-known source width.
- `dml.insert_select.cte_scope` (Translated) Statement-root CTE INSERT SELECT placement is provider-aware.
- `dml.merge.single_row` (Rejected) Canonical MERGE lowering is currently proven only for native SQL Server single-row USING (VALUES ...) statements; this provider remains fail-closed.
- `dml.nested_cte_scope` (Translated) Nested DML CTEs use scope-preserving direct lowering, including output ordinal ordering.
- `dml.returning.expression` (Translated) PostgreSQL rich RETURNING admits the proven binder-resolved local-row scalar/predicate subset, including local FROM/USING row sources. Subqueries, windows, aggregates, correlated references, and unproven functions remain fail-closed.
- `dml.returning_output` (Translated) PostgreSQL RETURNING preserves SELECT-like output lists through the structured DML path, including mixed wildcard/column outputs, qualified target columns, and the proven scalar/predicate expression subset over binder-resolved local target/FROM/USING row sources. Subqueries, windows, correlated outer references, and unproven functions remain fail-closed. Result-producing mutations are materialized through the DML execution boundary, and the returned-row count must still match the approved affected-row count before commit.
- `dml.target_alias` (Supported) PostgreSQL UPDATE/DELETE target aliases are preserved in the parsed document. They participate in binder qualifier resolution, hide the original target name, and render natively. The proven alias-hides-target contract can cross-lower with Firebird.
- `dml.update.boolean_assignment` (Translated) Boolean UPDATE assignment follows scalar-boolean capability.
- `dml.update.from` (Translated) PostgreSQL UPDATE ... FROM is represented structurally and emitted natively.
- `dml.update_expression` (Translated) UPDATE SET accepts structured scalar expressions.
- `dml.upsert_merge` (Translated) PostgreSQL supports the deterministic Core explicit conflict-target contract, including INSERT VALUES and assurance-backed INSERT SELECT. Explicit-target DO NOTHING permits multiple proposed rows; DO UPDATE remains limited to exactly one proposed row unless cardinality metadata proves a broader contract. Direct target = EXCLUDED.source assignments retain the existing portable lowering path. Native PostgreSQL additionally admits a closed deterministic conflict-update scalar algebra over EXCLUDED columns, unqualified current-row target columns, parameterized literals, unary +/- and arithmetic +, -, *, /, %. Rich expressions remain native-only; functions, predicates, concatenation, casts, CASE, subqueries, named constraints, partial-index predicates, and typed approval execution remain fail-closed.
- `expression.arithmetic` (Translated) Arithmetic operators are preserved structurally.
- `expression.boolean_literal_source` (Translated) Structured Core boolean values remain canonical. Raw SQL Server source rejects bare TRUE/FALSE before AST canonicalization because T-SQL bit constants use 0/1 and Core does not reinterpret those bare tokens as identifiers; quoted identifiers and numeric bit predicates remain available.
- `expression.boolean_select` (Supported) Boolean projection follows provider scalar-boolean capability.
- `expression.cast` (Translated) Standard CAST input is parsed into the closed algebraic SqlType model before normalization. Source spelling is retained for same-provider rendering. Cross-provider lowering uses typed semantics. Provider-native types carry explicit source-provider identity and fail closed at TargetCapability when no equivalent target type is proven. Raw PostgreSQL :: cast spelling remains source-dialect gated and is accepted only when the declared source dialect is PostgreSQL.
- `expression.concat` (Supported) The provider-native || operator is emitted.
- `expression.filter` (Supported) Native aggregate FILTER is supported by PostgreSQL 9.4+. An explicitly declared older target ServerVersion is rejected; an omitted version retains Core's current-supported-release baseline.
- `expression.interval` (Supported) PostgreSQL interval semantics are supported natively. Core canonicalizes INTERVAL 'literal' and emits the decoded interval value as a bound parameter cast to interval, so runtime data is kept out of target SQL text. Raw Core SQL accepts this PostgreSQL-style source literal only when the declared source dialect is PostgreSQL; structured Core input is independent of the raw source-syntax gate.
- `expression.like_escape` (Translated) Explicit single-character literal LIKE ESCAPE is represented structurally and emitted for all target providers while the pattern remains parameterized. Dynamic, empty, multi-character, and control-character escape specifications fail-closed. MySQL NO_BACKSLASH_ESCAPES source requires the explicit escape contract for raw LIKE; target rendering does not rely on provider-default escape semantics.
- `expression.modulo` (Supported) Native modulo operator is supported.
- `expression.unary_numeric` (Translated) Unary numeric +expr and -expr are represented structurally for non-literal operands across all providers; signed numeric literals preserve their existing literal representation. Unary plus is normalized as an identity operation and unary minus is emitted natively.
- `function.abbrev` (Supported) Native-only ABBREV accepts 1 argument(s). Types and semantics follow the server.
- `function.abs` (Supported) Core models ABS as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.acos` (Supported) Core models ACOS as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.acosd` (Supported) Native-only ACOSD accepts 1 argument(s). Types and semantics follow the server.
- `function.acosh` (Supported) Native-only ACOSH accepts 1 argument(s). Types and semantics follow the server.
- `function.add_months` (Rejected) SQL capability 'function.add_months' is unavailable for Postgres.
- `function.adddate` (Rejected) SQL capability 'function.adddate' is unavailable for Postgres.
- `function.addtime` (Rejected) SQL capability 'function.addtime' is unavailable for Postgres.
- `function.aes_decrypt` (Rejected) SQL capability 'function.aes_decrypt' is unavailable for Postgres.
- `function.aes_encrypt` (Rejected) SQL capability 'function.aes_encrypt' is unavailable for Postgres.
- `function.age` (Supported) Native-only AGE accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.any_value` (Rejected) SQL capability 'function.any_value' requires PostgreSQL 16.0+.
- `function.approx_count_distinct` (Rejected) SQL capability 'function.approx_count_distinct' is unavailable for Postgres.
- `function.approx_median` (Rejected) SQL capability 'function.approx_median' is unavailable for Postgres.
- `function.area` (Supported) Native-only AREA accepts 1 argument(s). Types and semantics follow the server.
- `function.array_agg` (Supported) Native-only ARRAY_AGG accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.array_append` (Supported) Native-only ARRAY_APPEND accepts 2 argument(s). Types and semantics follow the server.
- `function.array_cat` (Supported) Native-only ARRAY_CAT accepts 2 argument(s). Types and semantics follow the server.
- `function.array_dims` (Supported) Native-only ARRAY_DIMS accepts 1 argument(s). Types and semantics follow the server.
- `function.array_fill` (Supported) Native-only ARRAY_FILL accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.array_larger` (Supported) Native-only ARRAY_LARGER accepts 2 argument(s). Types and semantics follow the server.
- `function.array_length` (Supported) Native-only ARRAY_LENGTH accepts 2 argument(s). Types and semantics follow the server.
- `function.array_lower` (Supported) Native-only ARRAY_LOWER accepts 2 argument(s). Types and semantics follow the server.
- `function.array_ndims` (Supported) Native-only ARRAY_NDIMS accepts 1 argument(s). Types and semantics follow the server.
- `function.array_position` (Supported) Native-only ARRAY_POSITION accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.array_positions` (Supported) Native-only ARRAY_POSITIONS accepts 2 argument(s). Types and semantics follow the server.
- `function.array_prepend` (Supported) Native-only ARRAY_PREPEND accepts 2 argument(s). Types and semantics follow the server.
- `function.array_remove` (Supported) Native-only ARRAY_REMOVE accepts 2 argument(s). Types and semantics follow the server.
- `function.array_replace` (Supported) Native-only ARRAY_REPLACE accepts 3 argument(s). Types and semantics follow the server.
- `function.array_sample` (Rejected) SQL capability 'function.array_sample' requires PostgreSQL 16.0+.
- `function.array_shuffle` (Rejected) SQL capability 'function.array_shuffle' requires PostgreSQL 16.0+.
- `function.array_smaller` (Supported) Native-only ARRAY_SMALLER accepts 2 argument(s). Types and semantics follow the server.
- `function.array_to_json` (Supported) Native-only ARRAY_TO_JSON accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.array_to_string` (Supported) Native-only ARRAY_TO_STRING accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.array_to_tsvector` (Supported) Native-only ARRAY_TO_TSVECTOR accepts 1 argument(s). Types and semantics follow the server.
- `function.array_upper` (Supported) Native-only ARRAY_UPPER accepts 2 argument(s). Types and semantics follow the server.
- `function.ascii` (Supported) Native-only ASCII accepts 1 argument(s). Types and semantics follow the server.
- `function.ascii_char` (Rejected) SQL capability 'function.ascii_char' is unavailable for Postgres.
- `function.ascii_val` (Rejected) SQL capability 'function.ascii_val' is unavailable for Postgres.
- `function.asciistr` (Rejected) SQL capability 'function.asciistr' is unavailable for Postgres.
- `function.asin` (Supported) Core models ASIN as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.asind` (Supported) Native-only ASIND accepts 1 argument(s). Types and semantics follow the server.
- `function.asinh` (Supported) Native-only ASINH accepts 1 argument(s). Types and semantics follow the server.
- `function.atan` (Supported) Core models ATAN as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.atan2` (Supported) Native-only ATAN2 accepts 2 argument(s). Types and semantics follow the server.
- `function.atan2d` (Supported) Native-only ATAN2D accepts 2 argument(s). Types and semantics follow the server.
- `function.atand` (Supported) Native-only ATAND accepts 1 argument(s). Types and semantics follow the server.
- `function.atanh` (Supported) Native-only ATANH accepts 1 argument(s). Types and semantics follow the server.
- `function.atn2` (Rejected) SQL capability 'function.atn2' is unavailable for Postgres.
- `function.avg` (Supported) Core models AVG as a Aggregate function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.base64_decode` (Rejected) SQL capability 'function.base64_decode' is unavailable for Postgres.
- `function.base64_encode` (Rejected) SQL capability 'function.base64_encode' is unavailable for Postgres.
- `function.bin` (Rejected) SQL capability 'function.bin' is unavailable for Postgres.
- `function.bin_and` (Rejected) SQL capability 'function.bin_and' is unavailable for Postgres.
- `function.bin_not` (Rejected) SQL capability 'function.bin_not' is unavailable for Postgres.
- `function.bin_or` (Rejected) SQL capability 'function.bin_or' is unavailable for Postgres.
- `function.bin_shl` (Rejected) SQL capability 'function.bin_shl' is unavailable for Postgres.
- `function.bin_shl_rot` (Rejected) SQL capability 'function.bin_shl_rot' is unavailable for Postgres.
- `function.bin_shr` (Rejected) SQL capability 'function.bin_shr' is unavailable for Postgres.
- `function.bin_shr_rot` (Rejected) SQL capability 'function.bin_shr_rot' is unavailable for Postgres.
- `function.bin_to_num` (Rejected) SQL capability 'function.bin_to_num' is unavailable for Postgres.
- `function.bin_to_uuid` (Rejected) SQL capability 'function.bin_to_uuid' is unavailable for Postgres.
- `function.bin_xor` (Rejected) SQL capability 'function.bin_xor' is unavailable for Postgres.
- `function.bit` (Supported) Native-only BIT accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.bit_and` (Supported) Native-only BIT_AND accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.bit_and_agg` (Rejected) SQL capability 'function.bit_and_agg' is unavailable for Postgres.
- `function.bit_count` (Rejected) SQL capability 'function.bit_count' requires PostgreSQL 14.0+.
- `function.bit_length` (Supported) Native-only BIT_LENGTH accepts 1 argument(s). Types and semantics follow the server.
- `function.bit_or` (Supported) Native-only BIT_OR accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.bit_or_agg` (Rejected) SQL capability 'function.bit_or_agg' is unavailable for Postgres.
- `function.bit_xor` (Rejected) SQL capability 'function.bit_xor' requires PostgreSQL 14.0+.
- `function.bit_xor_agg` (Rejected) SQL capability 'function.bit_xor_agg' is unavailable for Postgres.
- `function.bitand` (Supported) Native-only BITAND accepts 2 argument(s). Types and semantics follow the server.
- `function.bitmap_bit_position` (Rejected) SQL capability 'function.bitmap_bit_position' is unavailable for Postgres.
- `function.bitmap_bucket_number` (Rejected) SQL capability 'function.bitmap_bucket_number' is unavailable for Postgres.
- `function.bitor` (Supported) Native-only BITOR accepts 2 argument(s). Types and semantics follow the server.
- `function.bitxor` (Supported) Native-only BITXOR accepts 2 argument(s). Types and semantics follow the server.
- `function.blob_append` (Rejected) SQL capability 'function.blob_append' is unavailable for Postgres.
- `function.bool` (Supported) Native-only BOOL accepts 1 argument(s). Types and semantics follow the server.
- `function.bool_and` (Supported) Native-only BOOL_AND accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.bool_or` (Supported) Native-only BOOL_OR accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.bound_box` (Supported) Native-only BOUND_BOX accepts 2 argument(s). Types and semantics follow the server.
- `function.box` (Supported) Native-only BOX accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.bpchar_larger` (Supported) Native-only BPCHAR_LARGER accepts 2 argument(s). Types and semantics follow the server.
- `function.bpchar_smaller` (Supported) Native-only BPCHAR_SMALLER accepts 2 argument(s). Types and semantics follow the server.
- `function.broadcast` (Supported) Native-only BROADCAST accepts 1 argument(s). Types and semantics follow the server.
- `function.btrim` (Supported) Native-only BTRIM accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.cardinality` (Supported) Native-only CARDINALITY accepts 1 argument(s). Types and semantics follow the server.
- `function.cashlarger` (Supported) Native-only CASHLARGER accepts 2 argument(s). Types and semantics follow the server.
- `function.cashsmaller` (Supported) Native-only CASHSMALLER accepts 2 argument(s). Types and semantics follow the server.
- `function.cbrt` (Supported) Native-only CBRT accepts 1 argument(s). Types and semantics follow the server.
- `function.center` (Supported) Native-only CENTER accepts 1 argument(s). Types and semantics follow the server.
- `function.changes` (Rejected) SQL capability 'function.changes' is unavailable for Postgres.
- `function.char` (Supported) Native-only CHAR accepts 1 argument(s). Types and semantics follow the server.
- `function.char_to_uuid` (Rejected) SQL capability 'function.char_to_uuid' is unavailable for Postgres.
- `function.chartorowid` (Rejected) SQL capability 'function.chartorowid' is unavailable for Postgres.
- `function.chr` (Supported) Native-only CHR accepts 1 argument(s). Types and semantics follow the server.
- `function.cidr` (Supported) Native-only CIDR accepts 1 argument(s). Types and semantics follow the server.
- `function.circle` (Supported) Native-only CIRCLE accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.clock_timestamp` (Supported) Native-only CLOCK_TIMESTAMP accepts 0 argument(s). Types and semantics follow the server.
- `function.coalesce` (Supported) Core models COALESCE with at least two arguments. Type coercion follows the target.
- `function.coercibility` (Rejected) SQL capability 'function.coercibility' is unavailable for Postgres.
- `function.col_description` (Supported) Native-only COL_DESCRIPTION accepts 2 argument(s). Types and semantics follow the server.
- `function.collation` (Rejected) SQL capability 'function.collation' is unavailable for Postgres.
- `function.compare_decfloat` (Rejected) SQL capability 'function.compare_decfloat' is unavailable for Postgres.
- `function.compose` (Rejected) SQL capability 'function.compose' is unavailable for Postgres.
- `function.compress` (Rejected) SQL capability 'function.compress' is unavailable for Postgres.
- `function.con_dbid_to_id` (Rejected) SQL capability 'function.con_dbid_to_id' is unavailable for Postgres.
- `function.con_guid_to_id` (Rejected) SQL capability 'function.con_guid_to_id' is unavailable for Postgres.
- `function.con_id_to_con_name` (Rejected) SQL capability 'function.con_id_to_con_name' is unavailable for Postgres.
- `function.con_id_to_dbid` (Rejected) SQL capability 'function.con_id_to_dbid' is unavailable for Postgres.
- `function.con_id_to_guid` (Rejected) SQL capability 'function.con_id_to_guid' is unavailable for Postgres.
- `function.con_id_to_uid` (Rejected) SQL capability 'function.con_id_to_uid' is unavailable for Postgres.
- `function.con_name_to_id` (Rejected) SQL capability 'function.con_name_to_id' is unavailable for Postgres.
- `function.con_uid_to_id` (Rejected) SQL capability 'function.con_uid_to_id' is unavailable for Postgres.
- `function.concat` (Supported) Native-only CONCAT accepts 1 to 100 argument(s). Types and semantics follow the server.
- `function.concat_ws` (Supported) Native-only CONCAT_WS accepts 2 to 100 argument(s). Types and semantics follow the server.
- `function.connection_id` (Rejected) SQL capability 'function.connection_id' is unavailable for Postgres.
- `function.conv` (Rejected) SQL capability 'function.conv' is unavailable for Postgres.
- `function.convert` (Supported) Native-only CONVERT accepts 3 argument(s). Types and semantics follow the server.
- `function.convert_from` (Supported) Native-only CONVERT_FROM accepts 2 argument(s). Types and semantics follow the server.
- `function.convert_to` (Supported) Native-only CONVERT_TO accepts 2 argument(s). Types and semantics follow the server.
- `function.convert_tz` (Rejected) SQL capability 'function.convert_tz' is unavailable for Postgres.
- `function.corr` (Supported) Native-only CORR accepts 2 expression(s) without DISTINCT, FILTER or OVER.
- `function.cos` (Supported) Core models COS as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.cosd` (Supported) Native-only COSD accepts 1 argument(s). Types and semantics follow the server.
- `function.cosh` (Supported) Native-only COSH accepts 1 argument(s). Types and semantics follow the server.
- `function.cosine_distance` (Rejected) SQL capability 'function.cosine_distance' is unavailable for Postgres.
- `function.cot` (Supported) Native-only COT accepts 1 argument(s). Types and semantics follow the server.
- `function.cotd` (Supported) Native-only COTD accepts 1 argument(s). Types and semantics follow the server.
- `function.count` (Supported) Core models COUNT as a Aggregate function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.covar_pop` (Supported) Native-only COVAR_POP accepts 2 expression(s) without DISTINCT, FILTER or OVER.
- `function.covar_samp` (Supported) Native-only COVAR_SAMP accepts 2 expression(s) without DISTINCT, FILTER or OVER.
- `function.crc32` (Rejected) SQL capability 'function.crc32' is unavailable for Postgres.
- `function.crypt_hash` (Rejected) SQL capability 'function.crypt_hash' is unavailable for Postgres.
- `function.cume_dist` (Supported) Core models CUME_DIST as a Window function with 0 to 0 arguments. Argument, window and provider restrictions still apply.
- `function.curdate` (Rejected) SQL capability 'function.curdate' is unavailable for Postgres.
- `function.current_database` (Supported) Native-only CURRENT_DATABASE accepts 0 argument(s). Types and semantics follow the server.
- `function.current_role` (Rejected) SQL capability 'function.current_role' is unavailable for Postgres.
- `function.current_schema` (Supported) Native-only CURRENT_SCHEMA accepts 0 argument(s). Types and semantics follow the server.
- `function.current_schemas` (Supported) Native-only CURRENT_SCHEMAS accepts 1 argument(s). Types and semantics follow the server.
- `function.curtime` (Rejected) SQL capability 'function.curtime' is unavailable for Postgres.
- `function.datalength` (Rejected) SQL capability 'function.datalength' is unavailable for Postgres.
- `function.date_add` (Rejected) SQL capability 'function.date_add' requires PostgreSQL 16.0+.
- `function.date_bin` (Rejected) SQL capability 'function.date_bin' requires PostgreSQL 14.0+.
- `function.date_larger` (Supported) Native-only DATE_LARGER accepts 2 argument(s). Types and semantics follow the server.
- `function.date_smaller` (Supported) Native-only DATE_SMALLER accepts 2 argument(s). Types and semantics follow the server.
- `function.date_subtract` (Rejected) SQL capability 'function.date_subtract' requires PostgreSQL 16.0+.
- `function.date_trunc` (Supported) Native-only DATE_TRUNC accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.datemultirange` (Rejected) SQL capability 'function.datemultirange' requires PostgreSQL 14.0+.
- `function.daterange` (Supported) Native-only DATERANGE accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.daterange_canonical` (Supported) Native-only DATERANGE_CANONICAL accepts 1 argument(s). Types and semantics follow the server.
- `function.daterange_subdiff` (Supported) Native-only DATERANGE_SUBDIFF accepts 2 argument(s). Types and semantics follow the server.
- `function.datetime` (Rejected) SQL capability 'function.datetime' is unavailable for Postgres.
- `function.dayname` (Rejected) SQL capability 'function.dayname' is unavailable for Postgres.
- `function.dayofmonth` (Rejected) SQL capability 'function.dayofmonth' is unavailable for Postgres.
- `function.dayofweek` (Rejected) SQL capability 'function.dayofweek' is unavailable for Postgres.
- `function.dayofyear` (Rejected) SQL capability 'function.dayofyear' is unavailable for Postgres.
- `function.decode` (Supported) Native-only DECODE accepts 2 argument(s). Types and semantics follow the server.
- `function.decompose` (Rejected) SQL capability 'function.decompose' is unavailable for Postgres.
- `function.degrees` (Supported) Native-only DEGREES accepts 1 argument(s). Types and semantics follow the server.
- `function.dense_rank` (Supported) Core models DENSE_RANK as a Window function with 0 to 0 arguments. Argument, window and provider restrictions still apply.
- `function.dexp` (Supported) Native-only DEXP accepts 1 argument(s). Types and semantics follow the server.
- `function.diagonal` (Supported) Native-only DIAGONAL accepts 1 argument(s). Types and semantics follow the server.
- `function.diameter` (Supported) Native-only DIAMETER accepts 1 argument(s). Types and semantics follow the server.
- `function.difference` (Rejected) SQL capability 'function.difference' is unavailable for Postgres.
- `function.div` (Supported) Native-only DIV accepts 2 argument(s). Types and semantics follow the server.
- `function.dlog1` (Supported) Native-only DLOG1 accepts 1 argument(s). Types and semantics follow the server.
- `function.dlog10` (Supported) Native-only DLOG10 accepts 1 argument(s). Types and semantics follow the server.
- `function.dround` (Supported) Native-only DROUND accepts 1 argument(s). Types and semantics follow the server.
- `function.dtrunc` (Supported) Native-only DTRUNC accepts 1 argument(s). Types and semantics follow the server.
- `function.dump` (Rejected) SQL capability 'function.dump' is unavailable for Postgres.
- `function.elt` (Rejected) SQL capability 'function.elt' is unavailable for Postgres.
- `function.empty_blob` (Rejected) SQL capability 'function.empty_blob' is unavailable for Postgres.
- `function.empty_clob` (Rejected) SQL capability 'function.empty_clob' is unavailable for Postgres.
- `function.encode` (Supported) Native-only ENCODE accepts 2 argument(s). Types and semantics follow the server.
- `function.erf` (Rejected) SQL capability 'function.erf' requires PostgreSQL 17.0+.
- `function.erfc` (Rejected) SQL capability 'function.erfc' requires PostgreSQL 17.0+.
- `function.every` (Supported) Native-only EVERY accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.exp` (Supported) Core models EXP as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.export_set` (Rejected) SQL capability 'function.export_set' is unavailable for Postgres.
- `function.extractvalue` (Rejected) SQL capability 'function.extractvalue' is unavailable for Postgres.
- `function.factorial` (Supported) Native-only FACTORIAL accepts 1 argument(s). Types and semantics follow the server.
- `function.family` (Supported) Native-only FAMILY accepts 1 argument(s). Types and semantics follow the server.
- `function.field` (Rejected) SQL capability 'function.field' is unavailable for Postgres.
- `function.find_in_set` (Rejected) SQL capability 'function.find_in_set' is unavailable for Postgres.
- `function.first_day` (Rejected) SQL capability 'function.first_day' is unavailable for Postgres.
- `function.first_value` (Supported) Core models FIRST_VALUE as a Window function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.float4` (Supported) Native-only FLOAT4 accepts 1 argument(s). Types and semantics follow the server.
- `function.float4larger` (Supported) Native-only FLOAT4LARGER accepts 2 argument(s). Types and semantics follow the server.
- `function.float4smaller` (Supported) Native-only FLOAT4SMALLER accepts 2 argument(s). Types and semantics follow the server.
- `function.float8` (Supported) Native-only FLOAT8 accepts 1 argument(s). Types and semantics follow the server.
- `function.float8larger` (Supported) Native-only FLOAT8LARGER accepts 2 argument(s). Types and semantics follow the server.
- `function.float8smaller` (Supported) Native-only FLOAT8SMALLER accepts 2 argument(s). Types and semantics follow the server.
- `function.floor` (Supported) Core models FLOOR as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.format` (Supported) Native scalar FORMAT with a format string and optional arguments.
- `function.format_bytes` (Rejected) SQL capability 'function.format_bytes' is unavailable for Postgres.
- `function.format_pico_time` (Rejected) SQL capability 'function.format_pico_time' is unavailable for Postgres.
- `function.format_type` (Supported) Native-only FORMAT_TYPE accepts 2 argument(s). Types and semantics follow the server.
- `function.found_rows` (Rejected) SQL capability 'function.found_rows' is unavailable for Postgres.
- `function.from_base64` (Rejected) SQL capability 'function.from_base64' is unavailable for Postgres.
- `function.from_days` (Rejected) SQL capability 'function.from_days' is unavailable for Postgres.
- `function.from_tz` (Rejected) SQL capability 'function.from_tz' is unavailable for Postgres.
- `function.from_unixtime` (Rejected) SQL capability 'function.from_unixtime' is unavailable for Postgres.
- `function.gcd` (Supported) Native-only GCD accepts 2 argument(s). Types and semantics follow the server.
- `function.gen_random_uuid` (Rejected) SQL capability 'function.gen_random_uuid' requires PostgreSQL 13.0+.
- `function.gen_uuid` (Rejected) SQL capability 'function.gen_uuid' is unavailable for Postgres.
- `function.get_bit` (Supported) Native-only GET_BIT accepts 2 argument(s). Types and semantics follow the server.
- `function.get_byte` (Supported) Native-only GET_BYTE accepts 2 argument(s). Types and semantics follow the server.
- `function.get_current_ts_config` (Supported) Native-only GET_CURRENT_TS_CONFIG accepts 0 argument(s). Types and semantics follow the server.
- `function.getdatabaseencoding` (Supported) Native-only GETDATABASEENCODING accepts 0 argument(s). Types and semantics follow the server.
- `function.glob` (Rejected) SQL capability 'function.glob' is unavailable for Postgres.
- `function.greatest` (Supported) Native-only GREATEST accepts 1 to 100 argument(s). Types and semantics follow the server.
- `function.group_id` (Rejected) SQL capability 'function.group_id' is unavailable for Postgres.
- `function.grouping` (Rejected) SQL capability 'function.grouping' is unavailable for Postgres.
- `function.grouping_id` (Rejected) SQL capability 'function.grouping_id' is unavailable for Postgres.
- `function.gtid_subset` (Rejected) SQL capability 'function.gtid_subset' is unavailable for Postgres.
- `function.gtid_subtract` (Rejected) SQL capability 'function.gtid_subtract' is unavailable for Postgres.
- `function.has_any_column_privilege` (Supported) Native-only HAS_ANY_COLUMN_PRIVILEGE accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.has_column_privilege` (Supported) Native-only HAS_COLUMN_PRIVILEGE accepts 3 to 4 argument(s). Types and semantics follow the server.
- `function.has_database_privilege` (Supported) Native-only HAS_DATABASE_PRIVILEGE accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.has_foreign_data_wrapper_privilege` (Supported) Native-only HAS_FOREIGN_DATA_WRAPPER_PRIVILEGE accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.has_function_privilege` (Supported) Native-only HAS_FUNCTION_PRIVILEGE accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.has_language_privilege` (Supported) Native-only HAS_LANGUAGE_PRIVILEGE accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.has_parameter_privilege` (Rejected) SQL capability 'function.has_parameter_privilege' requires PostgreSQL 15.0+.
- `function.has_schema_privilege` (Supported) Native-only HAS_SCHEMA_PRIVILEGE accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.has_sequence_privilege` (Supported) Native-only HAS_SEQUENCE_PRIVILEGE accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.has_server_privilege` (Supported) Native-only HAS_SERVER_PRIVILEGE accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.has_table_privilege` (Supported) Native-only HAS_TABLE_PRIVILEGE accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.has_tablespace_privilege` (Supported) Native-only HAS_TABLESPACE_PRIVILEGE accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.has_type_privilege` (Supported) Native-only HAS_TYPE_PRIVILEGE accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.hash` (Rejected) SQL capability 'function.hash' is unavailable for Postgres.
- `function.height` (Supported) Native-only HEIGHT accepts 1 argument(s). Types and semantics follow the server.
- `function.hex` (Rejected) SQL capability 'function.hex' is unavailable for Postgres.
- `function.hex_decode` (Rejected) SQL capability 'function.hex_decode' is unavailable for Postgres.
- `function.hex_encode` (Rejected) SQL capability 'function.hex_encode' is unavailable for Postgres.
- `function.hextoraw` (Rejected) SQL capability 'function.hextoraw' is unavailable for Postgres.
- `function.host` (Supported) Native-only HOST accepts 1 argument(s). Types and semantics follow the server.
- `function.hostmask` (Supported) Native-only HOSTMASK accepts 1 argument(s). Types and semantics follow the server.
- `function.icu_version` (Rejected) SQL capability 'function.icu_version' is unavailable for Postgres.
- `function.if` (Rejected) SQL capability 'function.if' is unavailable for Postgres.
- `function.iif` (Rejected) SQL capability 'function.iif' is unavailable for Postgres.
- `function.inet6_aton` (Rejected) SQL capability 'function.inet6_aton' is unavailable for Postgres.
- `function.inet6_ntoa` (Rejected) SQL capability 'function.inet6_ntoa' is unavailable for Postgres.
- `function.inet_aton` (Rejected) SQL capability 'function.inet_aton' is unavailable for Postgres.
- `function.inet_merge` (Supported) Native-only INET_MERGE accepts 2 argument(s). Types and semantics follow the server.
- `function.inet_ntoa` (Rejected) SQL capability 'function.inet_ntoa' is unavailable for Postgres.
- `function.inet_same_family` (Supported) Native-only INET_SAME_FAMILY accepts 2 argument(s). Types and semantics follow the server.
- `function.initcap` (Supported) Native-only INITCAP accepts 1 argument(s). Types and semantics follow the server.
- `function.inner_product` (Rejected) SQL capability 'function.inner_product' is unavailable for Postgres.
- `function.instr2` (Rejected) SQL capability 'function.instr2' is unavailable for Postgres.
- `function.instr4` (Rejected) SQL capability 'function.instr4' is unavailable for Postgres.
- `function.instrb` (Rejected) SQL capability 'function.instrb' is unavailable for Postgres.
- `function.instrc` (Rejected) SQL capability 'function.instrc' is unavailable for Postgres.
- `function.int2` (Supported) Native-only INT2 accepts 1 argument(s). Types and semantics follow the server.
- `function.int2larger` (Supported) Native-only INT2LARGER accepts 2 argument(s). Types and semantics follow the server.
- `function.int2smaller` (Supported) Native-only INT2SMALLER accepts 2 argument(s). Types and semantics follow the server.
- `function.int4` (Supported) Native-only INT4 accepts 1 argument(s). Types and semantics follow the server.
- `function.int4inc` (Supported) Native-only INT4INC accepts 1 argument(s). Types and semantics follow the server.
- `function.int4larger` (Supported) Native-only INT4LARGER accepts 2 argument(s). Types and semantics follow the server.
- `function.int4multirange` (Rejected) SQL capability 'function.int4multirange' requires PostgreSQL 14.0+.
- `function.int4range` (Supported) Native-only INT4RANGE accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.int4range_canonical` (Supported) Native-only INT4RANGE_CANONICAL accepts 1 argument(s). Types and semantics follow the server.
- `function.int4range_subdiff` (Supported) Native-only INT4RANGE_SUBDIFF accepts 2 argument(s). Types and semantics follow the server.
- `function.int4smaller` (Supported) Native-only INT4SMALLER accepts 2 argument(s). Types and semantics follow the server.
- `function.int8` (Supported) Native-only INT8 accepts 1 argument(s). Types and semantics follow the server.
- `function.int8dec` (Supported) Native-only INT8DEC accepts 1 argument(s). Types and semantics follow the server.
- `function.int8inc` (Supported) Native-only INT8INC accepts 1 argument(s). Types and semantics follow the server.
- `function.int8larger` (Supported) Native-only INT8LARGER accepts 2 argument(s). Types and semantics follow the server.
- `function.int8multirange` (Rejected) SQL capability 'function.int8multirange' requires PostgreSQL 14.0+.
- `function.int8range` (Supported) Native-only INT8RANGE accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.int8range_canonical` (Supported) Native-only INT8RANGE_CANONICAL accepts 1 argument(s). Types and semantics follow the server.
- `function.int8range_subdiff` (Supported) Native-only INT8RANGE_SUBDIFF accepts 2 argument(s). Types and semantics follow the server.
- `function.int8smaller` (Supported) Native-only INT8SMALLER accepts 2 argument(s). Types and semantics follow the server.
- `function.interval` (Supported) Native-only INTERVAL accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.interval_larger` (Supported) Native-only INTERVAL_LARGER accepts 2 argument(s). Types and semantics follow the server.
- `function.interval_smaller` (Supported) Native-only INTERVAL_SMALLER accepts 2 argument(s). Types and semantics follow the server.
- `function.is_free_lock` (Rejected) SQL capability 'function.is_free_lock' is unavailable for Postgres.
- `function.is_ipv4` (Rejected) SQL capability 'function.is_ipv4' is unavailable for Postgres.
- `function.is_ipv4_compat` (Rejected) SQL capability 'function.is_ipv4_compat' is unavailable for Postgres.
- `function.is_ipv4_mapped` (Rejected) SQL capability 'function.is_ipv4_mapped' is unavailable for Postgres.
- `function.is_ipv6` (Rejected) SQL capability 'function.is_ipv6' is unavailable for Postgres.
- `function.is_normalized` (Rejected) SQL capability 'function.is_normalized' requires PostgreSQL 13.0+.
- `function.is_used_lock` (Rejected) SQL capability 'function.is_used_lock' is unavailable for Postgres.
- `function.is_uuid` (Rejected) SQL capability 'function.is_uuid' is unavailable for Postgres.
- `function.isclosed` (Supported) Native-only ISCLOSED accepts 1 argument(s). Types and semantics follow the server.
- `function.isdate` (Rejected) SQL capability 'function.isdate' is unavailable for Postgres.
- `function.isempty` (Supported) Native-only ISEMPTY accepts 1 argument(s). Types and semantics follow the server.
- `function.isfinite` (Supported) Native-only ISFINITE accepts 1 argument(s). Types and semantics follow the server.
- `function.ishorizontal` (Supported) Native-only ISHORIZONTAL accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.isjson` (Rejected) SQL capability 'function.isjson' is unavailable for Postgres.
- `function.isnull` (Rejected) SQL capability 'function.isnull' is unavailable for Postgres.
- `function.isnumeric` (Rejected) SQL capability 'function.isnumeric' is unavailable for Postgres.
- `function.isopen` (Supported) Native-only ISOPEN accepts 1 argument(s). Types and semantics follow the server.
- `function.isparallel` (Supported) Native-only ISPARALLEL accepts 2 argument(s). Types and semantics follow the server.
- `function.isperp` (Supported) Native-only ISPERP accepts 2 argument(s). Types and semantics follow the server.
- `function.isvertical` (Supported) Native-only ISVERTICAL accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.json` (Rejected) SQL capability 'function.json' is unavailable for Postgres.
- `function.json_agg` (Supported) Native-only JSON_AGG accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.json_agg_strict` (Rejected) SQL capability 'function.json_agg_strict' requires PostgreSQL 16.0+.
- `function.json_array` (Rejected) SQL capability 'function.json_array' is unavailable for Postgres.
- `function.json_array_append` (Rejected) SQL capability 'function.json_array_append' is unavailable for Postgres.
- `function.json_array_insert` (Rejected) SQL capability 'function.json_array_insert' is unavailable for Postgres.
- `function.json_array_length` (Supported) Native-only JSON_ARRAY_LENGTH accepts 1 argument(s). Types and semantics follow the server.
- `function.json_arrayagg` (Rejected) SQL capability 'function.json_arrayagg' is unavailable for Postgres.
- `function.json_build_array` (Supported) Native-only JSON_BUILD_ARRAY accepts 0 to 100 argument(s). Types and semantics follow the server.
- `function.json_build_object` (Supported) Native-only JSON_BUILD_OBJECT accepts 0 to 100 arguments with complete key/value or path/value pairs.
- `function.json_contains` (Rejected) SQL capability 'function.json_contains' is unavailable for Postgres.
- `function.json_contains_path` (Rejected) SQL capability 'function.json_contains_path' is unavailable for Postgres.
- `function.json_depth` (Rejected) SQL capability 'function.json_depth' is unavailable for Postgres.
- `function.json_equal` (Rejected) SQL capability 'function.json_equal' is unavailable for Postgres.
- `function.json_error_position` (Rejected) SQL capability 'function.json_error_position' is unavailable for Postgres.
- `function.json_extract_path` (Supported) Native-only JSON_EXTRACT_PATH accepts 2 to 100 argument(s). Types and semantics follow the server.
- `function.json_extract_path_text` (Supported) Native-only JSON_EXTRACT_PATH_TEXT accepts 2 to 100 argument(s). Types and semantics follow the server.
- `function.json_group_array` (Rejected) SQL capability 'function.json_group_array' is unavailable for Postgres.
- `function.json_group_object` (Rejected) SQL capability 'function.json_group_object' is unavailable for Postgres.
- `function.json_insert` (Rejected) SQL capability 'function.json_insert' is unavailable for Postgres.
- `function.json_keys` (Rejected) SQL capability 'function.json_keys' is unavailable for Postgres.
- `function.json_length` (Rejected) SQL capability 'function.json_length' is unavailable for Postgres.
- `function.json_merge` (Rejected) SQL capability 'function.json_merge' is unavailable for Postgres.
- `function.json_merge_patch` (Rejected) SQL capability 'function.json_merge_patch' is unavailable for Postgres.
- `function.json_merge_preserve` (Rejected) SQL capability 'function.json_merge_preserve' is unavailable for Postgres.
- `function.json_mergepatch` (Rejected) SQL capability 'function.json_mergepatch' is unavailable for Postgres.
- `function.json_modify` (Rejected) SQL capability 'function.json_modify' is unavailable for Postgres.
- `function.json_object` (Supported) Native-only JSON_OBJECT accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.json_object_agg` (Supported) Native-only JSON_OBJECT_AGG accepts 2 expression(s) without DISTINCT, FILTER or OVER.
- `function.json_object_agg_strict` (Rejected) SQL capability 'function.json_object_agg_strict' requires PostgreSQL 16.0+.
- `function.json_object_agg_unique` (Rejected) SQL capability 'function.json_object_agg_unique' requires PostgreSQL 16.0+.
- `function.json_object_agg_unique_strict` (Rejected) SQL capability 'function.json_object_agg_unique_strict' requires PostgreSQL 16.0+.
- `function.json_objectagg` (Rejected) SQL capability 'function.json_objectagg' is unavailable for Postgres.
- `function.json_overlaps` (Rejected) SQL capability 'function.json_overlaps' is unavailable for Postgres.
- `function.json_patch` (Rejected) SQL capability 'function.json_patch' is unavailable for Postgres.
- `function.json_pretty` (Rejected) SQL capability 'function.json_pretty' is unavailable for Postgres.
- `function.json_query` (Rejected) SQL capability 'function.json_query' is unavailable for Postgres.
- `function.json_quote` (Rejected) SQL capability 'function.json_quote' is unavailable for Postgres.
- `function.json_remove` (Rejected) SQL capability 'function.json_remove' is unavailable for Postgres.
- `function.json_replace` (Rejected) SQL capability 'function.json_replace' is unavailable for Postgres.
- `function.json_scalar` (Rejected) SQL capability 'function.json_scalar' is unavailable for Postgres.
- `function.json_schema_valid` (Rejected) SQL capability 'function.json_schema_valid' is unavailable for Postgres.
- `function.json_schema_validation_report` (Rejected) SQL capability 'function.json_schema_validation_report' is unavailable for Postgres.
- `function.json_search` (Rejected) SQL capability 'function.json_search' is unavailable for Postgres.
- `function.json_serialize` (Rejected) SQL capability 'function.json_serialize' is unavailable for Postgres.
- `function.json_storage_free` (Rejected) SQL capability 'function.json_storage_free' is unavailable for Postgres.
- `function.json_storage_size` (Rejected) SQL capability 'function.json_storage_size' is unavailable for Postgres.
- `function.json_strip_nulls` (Supported) Native-only JSON_STRIP_NULLS accepts 1 argument(s). Types and semantics follow the server.
- `function.json_to_tsvector` (Supported) Native-only JSON_TO_TSVECTOR accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.json_type` (Rejected) SQL capability 'function.json_type' is unavailable for Postgres.
- `function.json_typeof` (Supported) Native-only JSON_TYPEOF accepts 1 argument(s). Types and semantics follow the server.
- `function.json_unquote` (Rejected) SQL capability 'function.json_unquote' is unavailable for Postgres.
- `function.json_valid` (Rejected) SQL capability 'function.json_valid' is unavailable for Postgres.
- `function.json_value` (Rejected) SQL capability 'function.json_value' is unavailable for Postgres.
- `function.jsonb` (Rejected) SQL capability 'function.jsonb' is unavailable for Postgres.
- `function.jsonb_agg` (Supported) Native-only JSONB_AGG accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.jsonb_agg_strict` (Rejected) SQL capability 'function.jsonb_agg_strict' requires PostgreSQL 16.0+.
- `function.jsonb_array` (Rejected) SQL capability 'function.jsonb_array' is unavailable for Postgres.
- `function.jsonb_array_length` (Supported) Native-only JSONB_ARRAY_LENGTH accepts 1 argument(s). Types and semantics follow the server.
- `function.jsonb_build_array` (Supported) Native-only JSONB_BUILD_ARRAY accepts 0 to 100 argument(s). Types and semantics follow the server.
- `function.jsonb_build_object` (Supported) Native-only JSONB_BUILD_OBJECT accepts 0 to 100 arguments with complete key/value or path/value pairs.
- `function.jsonb_extract` (Rejected) SQL capability 'function.jsonb_extract' is unavailable for Postgres.
- `function.jsonb_extract_path` (Supported) Native-only JSONB_EXTRACT_PATH accepts 2 to 100 argument(s). Types and semantics follow the server.
- `function.jsonb_extract_path_text` (Supported) Native-only JSONB_EXTRACT_PATH_TEXT accepts 2 to 100 argument(s). Types and semantics follow the server.
- `function.jsonb_group_array` (Rejected) SQL capability 'function.jsonb_group_array' is unavailable for Postgres.
- `function.jsonb_group_object` (Rejected) SQL capability 'function.jsonb_group_object' is unavailable for Postgres.
- `function.jsonb_insert` (Supported) Native-only JSONB_INSERT accepts 3 to 4 argument(s). Types and semantics follow the server.
- `function.jsonb_object` (Supported) Native-only JSONB_OBJECT accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.jsonb_object_agg` (Supported) Native-only JSONB_OBJECT_AGG accepts 2 expression(s) without DISTINCT, FILTER or OVER.
- `function.jsonb_object_agg_strict` (Rejected) SQL capability 'function.jsonb_object_agg_strict' requires PostgreSQL 16.0+.
- `function.jsonb_object_agg_unique` (Rejected) SQL capability 'function.jsonb_object_agg_unique' requires PostgreSQL 16.0+.
- `function.jsonb_object_agg_unique_strict` (Rejected) SQL capability 'function.jsonb_object_agg_unique_strict' requires PostgreSQL 16.0+.
- `function.jsonb_patch` (Rejected) SQL capability 'function.jsonb_patch' is unavailable for Postgres.
- `function.jsonb_path_exists` (Rejected) SQL capability 'function.jsonb_path_exists' requires PostgreSQL 12.0+.
- `function.jsonb_path_exists_opr` (Rejected) SQL capability 'function.jsonb_path_exists_opr' requires PostgreSQL 12.0+.
- `function.jsonb_path_exists_tz` (Rejected) SQL capability 'function.jsonb_path_exists_tz' requires PostgreSQL 13.0+.
- `function.jsonb_path_match` (Rejected) SQL capability 'function.jsonb_path_match' requires PostgreSQL 12.0+.
- `function.jsonb_path_match_opr` (Rejected) SQL capability 'function.jsonb_path_match_opr' requires PostgreSQL 12.0+.
- `function.jsonb_path_match_tz` (Rejected) SQL capability 'function.jsonb_path_match_tz' requires PostgreSQL 13.0+.
- `function.jsonb_path_query_array` (Rejected) SQL capability 'function.jsonb_path_query_array' requires PostgreSQL 12.0+.
- `function.jsonb_path_query_array_tz` (Rejected) SQL capability 'function.jsonb_path_query_array_tz' requires PostgreSQL 13.0+.
- `function.jsonb_path_query_first` (Rejected) SQL capability 'function.jsonb_path_query_first' requires PostgreSQL 12.0+.
- `function.jsonb_path_query_first_tz` (Rejected) SQL capability 'function.jsonb_path_query_first_tz' requires PostgreSQL 13.0+.
- `function.jsonb_pretty` (Supported) Native-only JSONB_PRETTY accepts 1 argument(s). Types and semantics follow the server.
- `function.jsonb_remove` (Rejected) SQL capability 'function.jsonb_remove' is unavailable for Postgres.
- `function.jsonb_replace` (Rejected) SQL capability 'function.jsonb_replace' is unavailable for Postgres.
- `function.jsonb_set` (Supported) Native-only JSONB_SET accepts 3 to 4 argument(s). Types and semantics follow the server.
- `function.jsonb_set_lax` (Supported) Native-only JSONB_SET_LAX accepts 3 to 5 argument(s). Types and semantics follow the server.
- `function.jsonb_strip_nulls` (Supported) Native-only JSONB_STRIP_NULLS accepts 1 argument(s). Types and semantics follow the server.
- `function.jsonb_to_tsvector` (Supported) Native-only JSONB_TO_TSVECTOR accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.jsonb_typeof` (Supported) Native-only JSONB_TYPEOF accepts 1 argument(s). Types and semantics follow the server.
- `function.julianday` (Rejected) SQL capability 'function.julianday' is unavailable for Postgres.
- `function.justify_days` (Supported) Native-only JUSTIFY_DAYS accepts 1 argument(s). Types and semantics follow the server.
- `function.justify_hours` (Supported) Native-only JUSTIFY_HOURS accepts 1 argument(s). Types and semantics follow the server.
- `function.justify_interval` (Supported) Native-only JUSTIFY_INTERVAL accepts 1 argument(s). Types and semantics follow the server.
- `function.kurtosis_pop` (Rejected) SQL capability 'function.kurtosis_pop' is unavailable for Postgres.
- `function.kurtosis_samp` (Rejected) SQL capability 'function.kurtosis_samp' is unavailable for Postgres.
- `function.l1_distance` (Rejected) SQL capability 'function.l1_distance' is unavailable for Postgres.
- `function.l2_distance` (Rejected) SQL capability 'function.l2_distance' is unavailable for Postgres.
- `function.lag` (Supported) Core models LAG as a Window function with 1 to 3 arguments. Argument, window and provider restrictions still apply.
- `function.lag.negative_offset` (Supported) Core permits a negative literal offset for LAG. Server execution is not verified.
- `function.last_day` (Rejected) SQL capability 'function.last_day' is unavailable for Postgres.
- `function.last_insert_id` (Rejected) SQL capability 'function.last_insert_id' is unavailable for Postgres.
- `function.last_insert_rowid` (Rejected) SQL capability 'function.last_insert_rowid' is unavailable for Postgres.
- `function.last_value` (Supported) Core models LAST_VALUE as a Window function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.lcase` (Rejected) SQL capability 'function.lcase' is unavailable for Postgres.
- `function.lcm` (Supported) Native-only LCM accepts 2 argument(s). Types and semantics follow the server.
- `function.lead` (Supported) Core models LEAD as a Window function with 1 to 3 arguments. Argument, window and provider restrictions still apply.
- `function.lead.negative_offset` (Supported) Core permits a negative literal offset for LEAD. Server execution is not verified.
- `function.least` (Supported) Native-only LEAST accepts 1 to 100 argument(s). Types and semantics follow the server.
- `function.left` (Supported) Native-only LEFT accepts 2 argument(s). Types and semantics follow the server.
- `function.left_shift` (Rejected) SQL capability 'function.left_shift' is unavailable for Postgres.
- `function.length2` (Rejected) SQL capability 'function.length2' is unavailable for Postgres.
- `function.length4` (Rejected) SQL capability 'function.length4' is unavailable for Postgres.
- `function.lengthb` (Rejected) SQL capability 'function.lengthb' is unavailable for Postgres.
- `function.lengthc` (Rejected) SQL capability 'function.lengthc' is unavailable for Postgres.
- `function.like` (Rejected) SQL capability 'function.like' is unavailable for Postgres.
- `function.like_escape` (Supported) Native-only LIKE_ESCAPE accepts 2 argument(s). Types and semantics follow the server.
- `function.likely` (Rejected) SQL capability 'function.likely' is unavailable for Postgres.
- `function.line` (Supported) Native-only LINE accepts 2 argument(s). Types and semantics follow the server.
- `function.ln` (Supported) Native-only LN accepts 1 argument(s). Types and semantics follow the server.
- `function.lnnvl` (Rejected) SQL capability 'function.lnnvl' is unavailable for Postgres.
- `function.log` (Supported) Native-only LOG accepts 1 to 2 argument(s). Base and argument order follow the server.
- `function.log10` (Supported) Native-only LOG10 accepts 1 argument(s). Types and semantics follow the server.
- `function.log2` (Rejected) SQL capability 'function.log2' is unavailable for Postgres.
- `function.lower` (Supported) Core models LOWER as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.lower_inc` (Supported) Native-only LOWER_INC accepts 1 argument(s). Types and semantics follow the server.
- `function.lower_inf` (Supported) Native-only LOWER_INF accepts 1 argument(s). Types and semantics follow the server.
- `function.lpad` (Supported) Native-only LPAD accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.lseg` (Supported) Native-only LSEG accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.ltrim` (Supported) Core models LTRIM as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.macaddr` (Supported) Native-only MACADDR accepts 1 argument(s). Types and semantics follow the server.
- `function.macaddr8` (Supported) Native-only MACADDR8 accepts 1 argument(s). Types and semantics follow the server.
- `function.macaddr8_set7bit` (Supported) Native-only MACADDR8_SET7BIT accepts 1 argument(s). Types and semantics follow the server.
- `function.make_date` (Supported) Native-only MAKE_DATE accepts 3 argument(s). Types and semantics follow the server.
- `function.make_dbkey` (Rejected) SQL capability 'function.make_dbkey' is unavailable for Postgres.
- `function.make_interval` (Supported) Native-only MAKE_INTERVAL accepts 0 to 7 argument(s). Types and semantics follow the server.
- `function.make_set` (Rejected) SQL capability 'function.make_set' is unavailable for Postgres.
- `function.make_time` (Supported) Native-only MAKE_TIME accepts 3 argument(s). Types and semantics follow the server.
- `function.make_timestamp` (Supported) Native-only MAKE_TIMESTAMP accepts 6 argument(s). Types and semantics follow the server.
- `function.make_timestamptz` (Supported) Native-only MAKE_TIMESTAMPTZ accepts 6 to 7 argument(s). Types and semantics follow the server.
- `function.makedate` (Rejected) SQL capability 'function.makedate' is unavailable for Postgres.
- `function.maketime` (Rejected) SQL capability 'function.maketime' is unavailable for Postgres.
- `function.masklen` (Supported) Native-only MASKLEN accepts 1 argument(s). Types and semantics follow the server.
- `function.max` (Supported) Core models MAX as a Aggregate function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.maxvalue` (Rejected) SQL capability 'function.maxvalue' is unavailable for Postgres.
- `function.mbrcontains` (Rejected) SQL capability 'function.mbrcontains' is unavailable for Postgres.
- `function.mbrcoveredby` (Rejected) SQL capability 'function.mbrcoveredby' is unavailable for Postgres.
- `function.mbrcovers` (Rejected) SQL capability 'function.mbrcovers' is unavailable for Postgres.
- `function.mbrdisjoint` (Rejected) SQL capability 'function.mbrdisjoint' is unavailable for Postgres.
- `function.mbrequals` (Rejected) SQL capability 'function.mbrequals' is unavailable for Postgres.
- `function.mbrintersects` (Rejected) SQL capability 'function.mbrintersects' is unavailable for Postgres.
- `function.mbroverlaps` (Rejected) SQL capability 'function.mbroverlaps' is unavailable for Postgres.
- `function.mbrtouches` (Rejected) SQL capability 'function.mbrtouches' is unavailable for Postgres.
- `function.mbrwithin` (Rejected) SQL capability 'function.mbrwithin' is unavailable for Postgres.
- `function.md5` (Supported) Native-only MD5 accepts 1 argument(s). Types and semantics follow the server.
- `function.median` (Rejected) SQL capability 'function.median' is unavailable for Postgres.
- `function.mid` (Rejected) SQL capability 'function.mid' is unavailable for Postgres.
- `function.min` (Supported) Core models MIN as a Aggregate function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.min_scale` (Supported) Native-only MIN_SCALE accepts 1 argument(s). Types and semantics follow the server.
- `function.minvalue` (Rejected) SQL capability 'function.minvalue' is unavailable for Postgres.
- `function.mod` (Supported) Native-only MOD accepts 2 argument(s). Types and semantics follow the server.
- `function.money` (Supported) Native-only MONEY accepts 1 argument(s). Types and semantics follow the server.
- `function.monthname` (Rejected) SQL capability 'function.monthname' is unavailable for Postgres.
- `function.months_between` (Rejected) SQL capability 'function.months_between' is unavailable for Postgres.
- `function.multirange` (Rejected) SQL capability 'function.multirange' requires PostgreSQL 14.0+.
- `function.name` (Supported) Native-only NAME accepts 1 argument(s). Types and semantics follow the server.
- `function.name_const` (Rejected) SQL capability 'function.name_const' is unavailable for Postgres.
- `function.nanvl` (Rejected) SQL capability 'function.nanvl' is unavailable for Postgres.
- `function.nchar` (Rejected) SQL capability 'function.nchar' is unavailable for Postgres.
- `function.nchr` (Rejected) SQL capability 'function.nchr' is unavailable for Postgres.
- `function.netmask` (Supported) Native-only NETMASK accepts 1 argument(s). Types and semantics follow the server.
- `function.network` (Supported) Native-only NETWORK accepts 1 argument(s). Types and semantics follow the server.
- `function.network_larger` (Supported) Native-only NETWORK_LARGER accepts 2 argument(s). Types and semantics follow the server.
- `function.network_smaller` (Supported) Native-only NETWORK_SMALLER accepts 2 argument(s). Types and semantics follow the server.
- `function.new_time` (Rejected) SQL capability 'function.new_time' is unavailable for Postgres.
- `function.next_day` (Rejected) SQL capability 'function.next_day' is unavailable for Postgres.
- `function.nls_charset_decl_len` (Rejected) SQL capability 'function.nls_charset_decl_len' is unavailable for Postgres.
- `function.nls_charset_id` (Rejected) SQL capability 'function.nls_charset_id' is unavailable for Postgres.
- `function.nls_charset_name` (Rejected) SQL capability 'function.nls_charset_name' is unavailable for Postgres.
- `function.nls_collation_id` (Rejected) SQL capability 'function.nls_collation_id' is unavailable for Postgres.
- `function.nls_collation_name` (Rejected) SQL capability 'function.nls_collation_name' is unavailable for Postgres.
- `function.nls_initcap` (Rejected) SQL capability 'function.nls_initcap' is unavailable for Postgres.
- `function.nls_lower` (Rejected) SQL capability 'function.nls_lower' is unavailable for Postgres.
- `function.nls_upper` (Rejected) SQL capability 'function.nls_upper' is unavailable for Postgres.
- `function.nlssort` (Rejected) SQL capability 'function.nlssort' is unavailable for Postgres.
- `function.normalize` (Rejected) SQL capability 'function.normalize' requires PostgreSQL 13.0+.
- `function.normalize_decfloat` (Rejected) SQL capability 'function.normalize_decfloat' is unavailable for Postgres.
- `function.notlike` (Supported) Native-only NOTLIKE accepts 2 argument(s). Types and semantics follow the server.
- `function.npoints` (Supported) Native-only NPOINTS accepts 1 argument(s). Types and semantics follow the server.
- `function.nth_value` (Supported) Core models NTH_VALUE as a Window function with 2 to 2 arguments. Argument, window and provider restrictions still apply.
- `function.ntile` (Supported) Core models NTILE as a Window function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.nullif` (Supported) Core models NULLIF as a Scalar function with 2 to 2 arguments. Argument, window and provider restrictions still apply.
- `function.num_nonnulls` (Supported) Native-only NUM_NONNULLS accepts 1 to 100 argument(s). Types and semantics follow the server.
- `function.num_nulls` (Supported) Native-only NUM_NULLS accepts 1 to 100 argument(s). Types and semantics follow the server.
- `function.numeric` (Supported) Native-only NUMERIC accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.numeric_div_trunc` (Supported) Native-only NUMERIC_DIV_TRUNC accepts 2 argument(s). Types and semantics follow the server.
- `function.numeric_exp` (Supported) Native-only NUMERIC_EXP accepts 1 argument(s). Types and semantics follow the server.
- `function.numeric_inc` (Supported) Native-only NUMERIC_INC accepts 1 argument(s). Types and semantics follow the server.
- `function.numeric_larger` (Supported) Native-only NUMERIC_LARGER accepts 2 argument(s). Types and semantics follow the server.
- `function.numeric_ln` (Supported) Native-only NUMERIC_LN accepts 1 argument(s). Types and semantics follow the server.
- `function.numeric_log` (Supported) Native-only NUMERIC_LOG accepts 2 argument(s). Types and semantics follow the server.
- `function.numeric_smaller` (Supported) Native-only NUMERIC_SMALLER accepts 2 argument(s). Types and semantics follow the server.
- `function.numeric_sqrt` (Supported) Native-only NUMERIC_SQRT accepts 1 argument(s). Types and semantics follow the server.
- `function.nummultirange` (Rejected) SQL capability 'function.nummultirange' requires PostgreSQL 14.0+.
- `function.numnode` (Supported) Native-only NUMNODE accepts 1 argument(s). Types and semantics follow the server.
- `function.numrange` (Supported) Native-only NUMRANGE accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.numrange_subdiff` (Supported) Native-only NUMRANGE_SUBDIFF accepts 2 argument(s). Types and semantics follow the server.
- `function.numtodsinterval` (Rejected) SQL capability 'function.numtodsinterval' is unavailable for Postgres.
- `function.numtoyminterval` (Rejected) SQL capability 'function.numtoyminterval' is unavailable for Postgres.
- `function.nvl2` (Rejected) SQL capability 'function.nvl2' is unavailable for Postgres.
- `function.obj_description` (Supported) Native-only OBJ_DESCRIPTION accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.oct` (Rejected) SQL capability 'function.oct' is unavailable for Postgres.
- `function.octet_length` (Supported) Native-only OCTET_LENGTH accepts 1 argument(s). Types and semantics follow the server.
- `function.oid` (Supported) Native-only OID accepts 1 argument(s). Types and semantics follow the server.
- `function.oidlarger` (Supported) Native-only OIDLARGER accepts 2 argument(s). Types and semantics follow the server.
- `function.oidsmaller` (Supported) Native-only OIDSMALLER accepts 2 argument(s). Types and semantics follow the server.
- `function.ora_hash` (Rejected) SQL capability 'function.ora_hash' is unavailable for Postgres.
- `function.oracle_sysdate` (Rejected) Oracle SYSDATE is native-only because its server-clock DATE semantics are not interchangeable with provider current-timestamp functions.
- `function.ord` (Rejected) SQL capability 'function.ord' is unavailable for Postgres.
- `function.overlaps` (Supported) Native-only OVERLAPS accepts 4 argument(s). Types and semantics follow the server.
- `function.overlay` (Supported) Native-only OVERLAY accepts 3 to 4 argument(s). Types and semantics follow the server.
- `function.parse_ident` (Supported) Native-only PARSE_IDENT accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.path` (Supported) Native-only PATH accepts 1 argument(s). Types and semantics follow the server.
- `function.patindex` (Rejected) SQL capability 'function.patindex' is unavailable for Postgres.
- `function.pclose` (Supported) Native-only PCLOSE accepts 1 argument(s). Types and semantics follow the server.
- `function.percent_rank` (Supported) Core models PERCENT_RANK as a Window function with 0 to 0 arguments. Argument, window and provider restrictions still apply.
- `function.period_add` (Rejected) SQL capability 'function.period_add' is unavailable for Postgres.
- `function.period_diff` (Rejected) SQL capability 'function.period_diff' is unavailable for Postgres.
- `function.pg_backend_pid` (Supported) Native-only PG_BACKEND_PID accepts 0 argument(s). Types and semantics follow the server.
- `function.pg_basetype` (Rejected) SQL capability 'function.pg_basetype' requires PostgreSQL 17.0+.
- `function.pg_blocking_pids` (Supported) Native-only PG_BLOCKING_PIDS accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_char_to_encoding` (Supported) Native-only PG_CHAR_TO_ENCODING accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_client_encoding` (Supported) Native-only PG_CLIENT_ENCODING accepts 0 argument(s). Types and semantics follow the server.
- `function.pg_collation_actual_version` (Supported) Native-only PG_COLLATION_ACTUAL_VERSION accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_collation_for` (Supported) Native-only PG_COLLATION_FOR accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_collation_is_visible` (Supported) Native-only PG_COLLATION_IS_VISIBLE accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_column_compression` (Rejected) SQL capability 'function.pg_column_compression' requires PostgreSQL 14.0+.
- `function.pg_column_is_updatable` (Supported) Native-only PG_COLUMN_IS_UPDATABLE accepts 3 argument(s). Types and semantics follow the server.
- `function.pg_column_size` (Supported) Native-only PG_COLUMN_SIZE accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_column_toast_chunk_id` (Rejected) SQL capability 'function.pg_column_toast_chunk_id' requires PostgreSQL 17.0+.
- `function.pg_conf_load_time` (Supported) Native-only PG_CONF_LOAD_TIME accepts 0 argument(s). Types and semantics follow the server.
- `function.pg_conversion_is_visible` (Supported) Native-only PG_CONVERSION_IS_VISIBLE accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_current_snapshot` (Rejected) SQL capability 'function.pg_current_snapshot' requires PostgreSQL 13.0+.
- `function.pg_current_wal_flush_lsn` (Supported) Native-only PG_CURRENT_WAL_FLUSH_LSN accepts 0 argument(s). Types and semantics follow the server.
- `function.pg_current_wal_insert_lsn` (Supported) Native-only PG_CURRENT_WAL_INSERT_LSN accepts 0 argument(s). Types and semantics follow the server.
- `function.pg_current_wal_lsn` (Supported) Native-only PG_CURRENT_WAL_LSN accepts 0 argument(s). Types and semantics follow the server.
- `function.pg_database_collation_actual_version` (Rejected) SQL capability 'function.pg_database_collation_actual_version' requires PostgreSQL 15.0+.
- `function.pg_database_size` (Supported) Native-only PG_DATABASE_SIZE accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_describe_object` (Supported) Native-only PG_DESCRIBE_OBJECT accepts 3 argument(s). Types and semantics follow the server.
- `function.pg_encoding_max_length` (Supported) Native-only PG_ENCODING_MAX_LENGTH accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_encoding_to_char` (Supported) Native-only PG_ENCODING_TO_CHAR accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_function_is_visible` (Supported) Native-only PG_FUNCTION_IS_VISIBLE accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_get_function_arg_default` (Supported) Native-only PG_GET_FUNCTION_ARG_DEFAULT accepts 2 argument(s). Types and semantics follow the server.
- `function.pg_get_function_arguments` (Supported) Native-only PG_GET_FUNCTION_ARGUMENTS accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_get_function_identity_arguments` (Supported) Native-only PG_GET_FUNCTION_IDENTITY_ARGUMENTS accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_get_function_result` (Supported) Native-only PG_GET_FUNCTION_RESULT accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_get_function_sqlbody` (Rejected) SQL capability 'function.pg_get_function_sqlbody' requires PostgreSQL 14.0+.
- `function.pg_get_functiondef` (Supported) Native-only PG_GET_FUNCTIONDEF accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_get_partition_constraintdef` (Supported) Native-only PG_GET_PARTITION_CONSTRAINTDEF accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_get_partkeydef` (Supported) Native-only PG_GET_PARTKEYDEF accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_get_replica_identity_index` (Rejected) SQL capability 'function.pg_get_replica_identity_index' requires PostgreSQL 17.0+.
- `function.pg_get_serial_sequence` (Supported) Native-only PG_GET_SERIAL_SEQUENCE accepts 2 argument(s). Types and semantics follow the server.
- `function.pg_get_statisticsobjdef` (Supported) Native-only PG_GET_STATISTICSOBJDEF accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_get_statisticsobjdef_columns` (Rejected) SQL capability 'function.pg_get_statisticsobjdef_columns' requires PostgreSQL 14.0+.
- `function.pg_get_statisticsobjdef_expressions` (Rejected) SQL capability 'function.pg_get_statisticsobjdef_expressions' requires PostgreSQL 14.0+.
- `function.pg_get_userbyid` (Supported) Native-only PG_GET_USERBYID accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_has_role` (Supported) Native-only PG_HAS_ROLE accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.pg_index_column_has_property` (Supported) Native-only PG_INDEX_COLUMN_HAS_PROPERTY accepts 3 argument(s). Types and semantics follow the server.
- `function.pg_index_has_property` (Supported) Native-only PG_INDEX_HAS_PROPERTY accepts 2 argument(s). Types and semantics follow the server.
- `function.pg_indexam_has_property` (Supported) Native-only PG_INDEXAM_HAS_PROPERTY accepts 2 argument(s). Types and semantics follow the server.
- `function.pg_indexes_size` (Supported) Native-only PG_INDEXES_SIZE accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_input_error_info` (Rejected) SQL capability 'function.pg_input_error_info' requires PostgreSQL 16.0+.
- `function.pg_input_is_valid` (Rejected) SQL capability 'function.pg_input_is_valid' requires PostgreSQL 16.0+.
- `function.pg_is_in_recovery` (Supported) Native-only PG_IS_IN_RECOVERY accepts 0 argument(s). Types and semantics follow the server.
- `function.pg_is_other_temp_schema` (Supported) Native-only PG_IS_OTHER_TEMP_SCHEMA accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_jit_available` (Supported) Native-only PG_JIT_AVAILABLE accepts 0 argument(s). Types and semantics follow the server.
- `function.pg_last_wal_receive_lsn` (Supported) Native-only PG_LAST_WAL_RECEIVE_LSN accepts 0 argument(s). Types and semantics follow the server.
- `function.pg_last_wal_replay_lsn` (Supported) Native-only PG_LAST_WAL_REPLAY_LSN accepts 0 argument(s). Types and semantics follow the server.
- `function.pg_last_xact_replay_timestamp` (Supported) Native-only PG_LAST_XACT_REPLAY_TIMESTAMP accepts 0 argument(s). Types and semantics follow the server.
- `function.pg_lsn` (Supported) Native-only PG_LSN accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_lsn_larger` (Supported) Native-only PG_LSN_LARGER accepts 2 argument(s). Types and semantics follow the server.
- `function.pg_lsn_smaller` (Supported) Native-only PG_LSN_SMALLER accepts 2 argument(s). Types and semantics follow the server.
- `function.pg_my_temp_schema` (Supported) Native-only PG_MY_TEMP_SCHEMA accepts 0 argument(s). Types and semantics follow the server.
- `function.pg_notification_queue_usage` (Supported) Native-only PG_NOTIFICATION_QUEUE_USAGE accepts 0 argument(s). Types and semantics follow the server.
- `function.pg_opclass_is_visible` (Supported) Native-only PG_OPCLASS_IS_VISIBLE accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_operator_is_visible` (Supported) Native-only PG_OPERATOR_IS_VISIBLE accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_opfamily_is_visible` (Supported) Native-only PG_OPFAMILY_IS_VISIBLE accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_partition_root` (Supported) Native-only PG_PARTITION_ROOT accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_postmaster_start_time` (Supported) Native-only PG_POSTMASTER_START_TIME accepts 0 argument(s). Types and semantics follow the server.
- `function.pg_relation_filenode` (Supported) Native-only PG_RELATION_FILENODE accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_relation_filepath` (Supported) Native-only PG_RELATION_FILEPATH accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_relation_is_publishable` (Supported) Native-only PG_RELATION_IS_PUBLISHABLE accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_relation_is_updatable` (Supported) Native-only PG_RELATION_IS_UPDATABLE accepts 2 argument(s). Types and semantics follow the server.
- `function.pg_relation_size` (Supported) Native-only PG_RELATION_SIZE accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.pg_safe_snapshot_blocking_pids` (Supported) Native-only PG_SAFE_SNAPSHOT_BLOCKING_PIDS accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_settings_get_flags` (Supported) Native-only PG_SETTINGS_GET_FLAGS accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_size_bytes` (Supported) Native-only PG_SIZE_BYTES accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_size_pretty` (Supported) Native-only PG_SIZE_PRETTY accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_snapshot_xmax` (Rejected) SQL capability 'function.pg_snapshot_xmax' requires PostgreSQL 13.0+.
- `function.pg_snapshot_xmin` (Rejected) SQL capability 'function.pg_snapshot_xmin' requires PostgreSQL 13.0+.
- `function.pg_stat_get_analyze_count` (Rejected) SQL capability 'function.pg_stat_get_analyze_count' requires PostgreSQL 17.0+.
- `function.pg_stat_get_autoanalyze_count` (Rejected) SQL capability 'function.pg_stat_get_autoanalyze_count' requires PostgreSQL 17.0+.
- `function.pg_stat_get_autovacuum_count` (Rejected) SQL capability 'function.pg_stat_get_autovacuum_count' requires PostgreSQL 17.0+.
- `function.pg_stat_get_backend_activity_start` (Rejected) SQL capability 'function.pg_stat_get_backend_activity_start' requires PostgreSQL 17.0+.
- `function.pg_stat_get_backend_client_port` (Rejected) SQL capability 'function.pg_stat_get_backend_client_port' requires PostgreSQL 17.0+.
- `function.pg_stat_get_backend_dbid` (Rejected) SQL capability 'function.pg_stat_get_backend_dbid' requires PostgreSQL 17.0+.
- `function.pg_stat_get_backend_pid` (Rejected) SQL capability 'function.pg_stat_get_backend_pid' requires PostgreSQL 17.0+.
- `function.pg_stat_get_backend_start` (Rejected) SQL capability 'function.pg_stat_get_backend_start' requires PostgreSQL 17.0+.
- `function.pg_stat_get_backend_userid` (Rejected) SQL capability 'function.pg_stat_get_backend_userid' requires PostgreSQL 17.0+.
- `function.pg_stat_get_backend_wait_event` (Rejected) SQL capability 'function.pg_stat_get_backend_wait_event' requires PostgreSQL 17.0+.
- `function.pg_stat_get_backend_wait_event_type` (Rejected) SQL capability 'function.pg_stat_get_backend_wait_event_type' requires PostgreSQL 17.0+.
- `function.pg_stat_get_backend_xact_start` (Rejected) SQL capability 'function.pg_stat_get_backend_xact_start' requires PostgreSQL 17.0+.
- `function.pg_stat_get_bgwriter_buf_written_clean` (Rejected) SQL capability 'function.pg_stat_get_bgwriter_buf_written_clean' requires PostgreSQL 17.0+.
- `function.pg_stat_get_bgwriter_maxwritten_clean` (Rejected) SQL capability 'function.pg_stat_get_bgwriter_maxwritten_clean' requires PostgreSQL 17.0+.
- `function.pg_stat_get_blocks_fetched` (Rejected) SQL capability 'function.pg_stat_get_blocks_fetched' requires PostgreSQL 17.0+.
- `function.pg_stat_get_blocks_hit` (Rejected) SQL capability 'function.pg_stat_get_blocks_hit' requires PostgreSQL 17.0+.
- `function.pg_stat_get_buf_alloc` (Rejected) SQL capability 'function.pg_stat_get_buf_alloc' requires PostgreSQL 17.0+.
- `function.pg_stat_get_checkpointer_buffers_written` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_buffers_written' requires PostgreSQL 17.0+.
- `function.pg_stat_get_checkpointer_num_requested` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_num_requested' requires PostgreSQL 17.0+.
- `function.pg_stat_get_checkpointer_num_timed` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_num_timed' requires PostgreSQL 17.0+.
- `function.pg_stat_get_checkpointer_restartpoints_performed` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_restartpoints_performed' requires PostgreSQL 17.0+.
- `function.pg_stat_get_checkpointer_restartpoints_requested` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_restartpoints_requested' requires PostgreSQL 17.0+.
- `function.pg_stat_get_checkpointer_restartpoints_timed` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_restartpoints_timed' requires PostgreSQL 17.0+.
- `function.pg_stat_get_checkpointer_sync_time` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_sync_time' requires PostgreSQL 17.0+.
- `function.pg_stat_get_checkpointer_write_time` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_write_time' requires PostgreSQL 17.0+.
- `function.pg_stat_get_db_active_time` (Rejected) SQL capability 'function.pg_stat_get_db_active_time' requires PostgreSQL 17.0+.
- `function.pg_stat_get_db_blk_read_time` (Rejected) SQL capability 'function.pg_stat_get_db_blk_read_time' requires PostgreSQL 17.0+.
- `function.pg_stat_get_db_blk_write_time` (Rejected) SQL capability 'function.pg_stat_get_db_blk_write_time' requires PostgreSQL 17.0+.
- `function.pg_stat_get_db_blocks_fetched` (Rejected) SQL capability 'function.pg_stat_get_db_blocks_fetched' requires PostgreSQL 17.0+.
- `function.pg_stat_get_db_blocks_hit` (Rejected) SQL capability 'function.pg_stat_get_db_blocks_hit' requires PostgreSQL 17.0+.
- `function.pg_stat_get_db_checksum_failures` (Rejected) SQL capability 'function.pg_stat_get_db_checksum_failures' requires PostgreSQL 17.0+.
- `function.pg_stat_get_db_checksum_last_failure` (Rejected) SQL capability 'function.pg_stat_get_db_checksum_last_failure' requires PostgreSQL 17.0+.
- `function.pg_stat_get_db_conflict_all` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_all' requires PostgreSQL 17.0+.
- `function.pg_stat_get_db_conflict_bufferpin` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_bufferpin' requires PostgreSQL 17.0+.
- `function.pg_stat_get_db_conflict_lock` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_lock' requires PostgreSQL 17.0+.
- `function.pg_stat_get_db_conflict_logicalslot` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_logicalslot' requires PostgreSQL 17.0+.
- `function.pg_stat_get_db_conflict_snapshot` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_snapshot' requires PostgreSQL 17.0+.
- `function.pg_stat_get_db_conflict_startup_deadlock` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_startup_deadlock' requires PostgreSQL 17.0+.
- `function.pg_stat_get_db_conflict_tablespace` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_tablespace' requires PostgreSQL 17.0+.
- `function.pg_stat_get_db_deadlocks` (Rejected) SQL capability 'function.pg_stat_get_db_deadlocks' requires PostgreSQL 17.0+.
- `function.pg_stat_get_db_idle_in_transaction_time` (Rejected) SQL capability 'function.pg_stat_get_db_idle_in_transaction_time' requires PostgreSQL 17.0+.
- `function.pg_stat_get_db_numbackends` (Rejected) SQL capability 'function.pg_stat_get_db_numbackends' requires PostgreSQL 17.0+.
- `function.pg_stat_get_db_session_time` (Rejected) SQL capability 'function.pg_stat_get_db_session_time' requires PostgreSQL 17.0+.
- `function.pg_stat_get_db_sessions` (Rejected) SQL capability 'function.pg_stat_get_db_sessions' requires PostgreSQL 17.0+.
- `function.pg_stat_get_db_sessions_abandoned` (Rejected) SQL capability 'function.pg_stat_get_db_sessions_abandoned' requires PostgreSQL 17.0+.
- `function.pg_stat_get_db_sessions_fatal` (Rejected) SQL capability 'function.pg_stat_get_db_sessions_fatal' requires PostgreSQL 17.0+.
- `function.pg_stat_get_db_sessions_killed` (Rejected) SQL capability 'function.pg_stat_get_db_sessions_killed' requires PostgreSQL 17.0+.
- `function.pg_stat_get_db_stat_reset_time` (Rejected) SQL capability 'function.pg_stat_get_db_stat_reset_time' requires PostgreSQL 17.0+.
- `function.pg_stat_get_db_temp_bytes` (Rejected) SQL capability 'function.pg_stat_get_db_temp_bytes' requires PostgreSQL 17.0+.
- `function.pg_stat_get_db_temp_files` (Rejected) SQL capability 'function.pg_stat_get_db_temp_files' requires PostgreSQL 17.0+.
- `function.pg_stat_get_db_tuples_deleted` (Rejected) SQL capability 'function.pg_stat_get_db_tuples_deleted' requires PostgreSQL 17.0+.
- `function.pg_stat_get_db_tuples_fetched` (Rejected) SQL capability 'function.pg_stat_get_db_tuples_fetched' requires PostgreSQL 17.0+.
- `function.pg_stat_get_db_tuples_inserted` (Rejected) SQL capability 'function.pg_stat_get_db_tuples_inserted' requires PostgreSQL 17.0+.
- `function.pg_stat_get_db_tuples_returned` (Rejected) SQL capability 'function.pg_stat_get_db_tuples_returned' requires PostgreSQL 17.0+.
- `function.pg_stat_get_db_tuples_updated` (Rejected) SQL capability 'function.pg_stat_get_db_tuples_updated' requires PostgreSQL 17.0+.
- `function.pg_stat_get_db_xact_commit` (Rejected) SQL capability 'function.pg_stat_get_db_xact_commit' requires PostgreSQL 17.0+.
- `function.pg_stat_get_db_xact_rollback` (Rejected) SQL capability 'function.pg_stat_get_db_xact_rollback' requires PostgreSQL 17.0+.
- `function.pg_stat_get_dead_tuples` (Rejected) SQL capability 'function.pg_stat_get_dead_tuples' requires PostgreSQL 17.0+.
- `function.pg_stat_get_function_calls` (Rejected) SQL capability 'function.pg_stat_get_function_calls' requires PostgreSQL 17.0+.
- `function.pg_stat_get_function_self_time` (Rejected) SQL capability 'function.pg_stat_get_function_self_time' requires PostgreSQL 17.0+.
- `function.pg_stat_get_function_total_time` (Rejected) SQL capability 'function.pg_stat_get_function_total_time' requires PostgreSQL 17.0+.
- `function.pg_stat_get_ins_since_vacuum` (Rejected) SQL capability 'function.pg_stat_get_ins_since_vacuum' requires PostgreSQL 17.0+.
- `function.pg_stat_get_last_analyze_time` (Rejected) SQL capability 'function.pg_stat_get_last_analyze_time' requires PostgreSQL 17.0+.
- `function.pg_stat_get_last_autoanalyze_time` (Rejected) SQL capability 'function.pg_stat_get_last_autoanalyze_time' requires PostgreSQL 17.0+.
- `function.pg_stat_get_last_autovacuum_time` (Rejected) SQL capability 'function.pg_stat_get_last_autovacuum_time' requires PostgreSQL 17.0+.
- `function.pg_stat_get_last_vacuum_time` (Rejected) SQL capability 'function.pg_stat_get_last_vacuum_time' requires PostgreSQL 17.0+.
- `function.pg_stat_get_lastscan` (Rejected) SQL capability 'function.pg_stat_get_lastscan' requires PostgreSQL 17.0+.
- `function.pg_stat_get_live_tuples` (Rejected) SQL capability 'function.pg_stat_get_live_tuples' requires PostgreSQL 17.0+.
- `function.pg_stat_get_mod_since_analyze` (Rejected) SQL capability 'function.pg_stat_get_mod_since_analyze' requires PostgreSQL 17.0+.
- `function.pg_stat_get_numscans` (Rejected) SQL capability 'function.pg_stat_get_numscans' requires PostgreSQL 17.0+.
- `function.pg_stat_get_snapshot_timestamp` (Rejected) SQL capability 'function.pg_stat_get_snapshot_timestamp' requires PostgreSQL 17.0+.
- `function.pg_stat_get_tuples_deleted` (Rejected) SQL capability 'function.pg_stat_get_tuples_deleted' requires PostgreSQL 17.0+.
- `function.pg_stat_get_tuples_fetched` (Rejected) SQL capability 'function.pg_stat_get_tuples_fetched' requires PostgreSQL 17.0+.
- `function.pg_stat_get_tuples_hot_updated` (Rejected) SQL capability 'function.pg_stat_get_tuples_hot_updated' requires PostgreSQL 17.0+.
- `function.pg_stat_get_tuples_inserted` (Rejected) SQL capability 'function.pg_stat_get_tuples_inserted' requires PostgreSQL 17.0+.
- `function.pg_stat_get_tuples_newpage_updated` (Rejected) SQL capability 'function.pg_stat_get_tuples_newpage_updated' requires PostgreSQL 17.0+.
- `function.pg_stat_get_tuples_returned` (Rejected) SQL capability 'function.pg_stat_get_tuples_returned' requires PostgreSQL 17.0+.
- `function.pg_stat_get_tuples_updated` (Rejected) SQL capability 'function.pg_stat_get_tuples_updated' requires PostgreSQL 17.0+.
- `function.pg_stat_get_vacuum_count` (Rejected) SQL capability 'function.pg_stat_get_vacuum_count' requires PostgreSQL 17.0+.
- `function.pg_stat_get_xact_blocks_fetched` (Rejected) SQL capability 'function.pg_stat_get_xact_blocks_fetched' requires PostgreSQL 17.0+.
- `function.pg_stat_get_xact_blocks_hit` (Rejected) SQL capability 'function.pg_stat_get_xact_blocks_hit' requires PostgreSQL 17.0+.
- `function.pg_stat_get_xact_function_calls` (Rejected) SQL capability 'function.pg_stat_get_xact_function_calls' requires PostgreSQL 17.0+.
- `function.pg_stat_get_xact_function_self_time` (Rejected) SQL capability 'function.pg_stat_get_xact_function_self_time' requires PostgreSQL 17.0+.
- `function.pg_stat_get_xact_function_total_time` (Rejected) SQL capability 'function.pg_stat_get_xact_function_total_time' requires PostgreSQL 17.0+.
- `function.pg_stat_get_xact_numscans` (Rejected) SQL capability 'function.pg_stat_get_xact_numscans' requires PostgreSQL 17.0+.
- `function.pg_stat_get_xact_tuples_deleted` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_deleted' requires PostgreSQL 17.0+.
- `function.pg_stat_get_xact_tuples_fetched` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_fetched' requires PostgreSQL 17.0+.
- `function.pg_stat_get_xact_tuples_hot_updated` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_hot_updated' requires PostgreSQL 17.0+.
- `function.pg_stat_get_xact_tuples_inserted` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_inserted' requires PostgreSQL 17.0+.
- `function.pg_stat_get_xact_tuples_newpage_updated` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_newpage_updated' requires PostgreSQL 17.0+.
- `function.pg_stat_get_xact_tuples_returned` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_returned' requires PostgreSQL 17.0+.
- `function.pg_stat_get_xact_tuples_updated` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_updated' requires PostgreSQL 17.0+.
- `function.pg_statistics_obj_is_visible` (Supported) Native-only PG_STATISTICS_OBJ_IS_VISIBLE accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_table_is_visible` (Supported) Native-only PG_TABLE_IS_VISIBLE accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_table_size` (Supported) Native-only PG_TABLE_SIZE accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_tablespace_size` (Supported) Native-only PG_TABLESPACE_SIZE accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_total_relation_size` (Supported) Native-only PG_TOTAL_RELATION_SIZE accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_trigger_depth` (Supported) Native-only PG_TRIGGER_DEPTH accepts 0 argument(s). Types and semantics follow the server.
- `function.pg_ts_config_is_visible` (Supported) Native-only PG_TS_CONFIG_IS_VISIBLE accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_ts_dict_is_visible` (Supported) Native-only PG_TS_DICT_IS_VISIBLE accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_ts_parser_is_visible` (Supported) Native-only PG_TS_PARSER_IS_VISIBLE accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_ts_template_is_visible` (Supported) Native-only PG_TS_TEMPLATE_IS_VISIBLE accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_type_is_visible` (Supported) Native-only PG_TYPE_IS_VISIBLE accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_typeof` (Supported) Native-only PG_TYPEOF accepts 1 argument(s). Types and semantics follow the server.
- `function.pg_visible_in_snapshot` (Rejected) SQL capability 'function.pg_visible_in_snapshot' requires PostgreSQL 13.0+.
- `function.pg_wal_lsn_diff` (Supported) Native-only PG_WAL_LSN_DIFF accepts 2 argument(s). Types and semantics follow the server.
- `function.pg_walfile_name` (Supported) Native-only PG_WALFILE_NAME accepts 1 argument(s). Types and semantics follow the server.
- `function.phraseto_tsquery` (Supported) Native-only PHRASETO_TSQUERY accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.pi` (Supported) Native-only PI accepts 0 argument(s). Types and semantics follow the server.
- `function.plainto_tsquery` (Supported) Native-only PLAINTO_TSQUERY accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.point` (Supported) Native-only POINT accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.polygon` (Supported) Native-only POLYGON accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.popen` (Supported) Native-only POPEN accepts 1 argument(s). Types and semantics follow the server.
- `function.position` (Supported) POSITION(needle IN haystack) uses the canonical string-search operation. Firebird also accepts comma syntax and a native-only optional start position.
- `function.pow` (Supported) Native-only POW accepts 2 argument(s). Types and semantics follow the server.
- `function.power` (Supported) Native-only POWER accepts 2 argument(s). Types and semantics follow the server.
- `function.printf` (Rejected) SQL capability 'function.printf' is unavailable for Postgres.
- `function.ps_current_thread_id` (Rejected) SQL capability 'function.ps_current_thread_id' is unavailable for Postgres.
- `function.ps_thread_id` (Rejected) SQL capability 'function.ps_thread_id' is unavailable for Postgres.
- `function.qualified` (Supported) Provider-native qualified function identifiers preserve database/schema/package qualification for same-provider compilation. Cross-provider namespace identity remains fail-closed rather than being silently reinterpreted.
- `function.quantize` (Rejected) SQL capability 'function.quantize' is unavailable for Postgres.
- `function.querytree` (Supported) Native-only QUERYTREE accepts 1 argument(s). Types and semantics follow the server.
- `function.quote` (Rejected) SQL capability 'function.quote' is unavailable for Postgres.
- `function.quote_ident` (Supported) Native-only QUOTE_IDENT accepts 1 argument(s). Types and semantics follow the server.
- `function.quote_literal` (Supported) Native-only QUOTE_LITERAL accepts 1 argument(s). Types and semantics follow the server.
- `function.quote_nullable` (Supported) Native-only QUOTE_NULLABLE accepts 1 argument(s). Types and semantics follow the server.
- `function.quoted_identifier` (Supported) Provider-native quoted function identifiers preserve per-part quote intent and case-sensitive identity for same-provider compilation. Cross-provider quoted function identity remains fail-closed because delimiter, case-folding, and namespace semantics are provider-bound.
- `function.quotename` (Rejected) SQL capability 'function.quotename' is unavailable for Postgres.
- `function.radians` (Supported) Native-only RADIANS accepts 1 argument(s). Types and semantics follow the server.
- `function.radius` (Supported) Native-only RADIUS accepts 1 argument(s). Types and semantics follow the server.
- `function.random` (Supported) Native RANDOM() with no arguments.
- `function.random_bytes` (Rejected) SQL capability 'function.random_bytes' is unavailable for Postgres.
- `function.randomblob` (Rejected) SQL capability 'function.randomblob' is unavailable for Postgres.
- `function.range_agg` (Rejected) SQL capability 'function.range_agg' requires PostgreSQL 14.0+.
- `function.range_intersect_agg` (Rejected) SQL capability 'function.range_intersect_agg' requires PostgreSQL 14.0+.
- `function.range_merge` (Supported) Native-only RANGE_MERGE accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.rank` (Supported) Core models RANK as a Window function with 0 to 0 arguments. Argument, window and provider restrictions still apply.
- `function.raw_to_uuid` (Rejected) SQL capability 'function.raw_to_uuid' is unavailable for Postgres.
- `function.rawtohex` (Rejected) SQL capability 'function.rawtohex' is unavailable for Postgres.
- `function.rawtonhex` (Rejected) SQL capability 'function.rawtonhex' is unavailable for Postgres.
- `function.rdb$role_in_use` (Rejected) SQL capability 'function.rdb$role_in_use' is unavailable for Postgres.
- `function.regexp_count` (Supported) Native-only REGEXP_COUNT accepts 2 to 4 argument(s). Types and semantics follow the server.
- `function.regexp_instr` (Supported) Native-only REGEXP_INSTR accepts 2 to 7 argument(s). Types and semantics follow the server.
- `function.regexp_match` (Supported) Native-only REGEXP_MATCH accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.regexp_replace` (Supported) Native-only REGEXP_REPLACE accepts 3 to 6 argument(s). Types and semantics follow the server.
- `function.regexp_split_to_array` (Supported) Native-only REGEXP_SPLIT_TO_ARRAY accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.regexp_substr` (Supported) Native-only REGEXP_SUBSTR accepts 2 to 6 argument(s). Types and semantics follow the server.
- `function.regr_avgx` (Supported) Native-only REGR_AVGX accepts 2 expression(s) without DISTINCT, FILTER or OVER.
- `function.regr_avgy` (Supported) Native-only REGR_AVGY accepts 2 expression(s) without DISTINCT, FILTER or OVER.
- `function.regr_count` (Supported) Native-only REGR_COUNT accepts 2 expression(s) without DISTINCT, FILTER or OVER.
- `function.regr_intercept` (Supported) Native-only REGR_INTERCEPT accepts 2 expression(s) without DISTINCT, FILTER or OVER.
- `function.regr_r2` (Supported) Native-only REGR_R2 accepts 2 expression(s) without DISTINCT, FILTER or OVER.
- `function.regr_slope` (Supported) Native-only REGR_SLOPE accepts 2 expression(s) without DISTINCT, FILTER or OVER.
- `function.regr_sxx` (Supported) Native-only REGR_SXX accepts 2 expression(s) without DISTINCT, FILTER or OVER.
- `function.regr_sxy` (Supported) Native-only REGR_SXY accepts 2 expression(s) without DISTINCT, FILTER or OVER.
- `function.regr_syy` (Supported) Native-only REGR_SYY accepts 2 expression(s) without DISTINCT, FILTER or OVER.
- `function.remainder` (Rejected) SQL capability 'function.remainder' is unavailable for Postgres.
- `function.replace` (Supported) Native-only REPLACE accepts three arguments. Oracle also accepts two. Cross-provider collation, NULL and truncation semantics are not guaranteed.
- `function.reverse` (Supported) Native-only REVERSE accepts 1 argument(s). Types and semantics follow the server.
- `function.right` (Supported) Native-only RIGHT accepts 2 argument(s). Types and semantics follow the server.
- `function.right_shift` (Rejected) SQL capability 'function.right_shift' is unavailable for Postgres.
- `function.roles_graphml` (Rejected) SQL capability 'function.roles_graphml' is unavailable for Postgres.
- `function.round` (Supported) Core models ROUND as a Scalar function with 1 to 2 arguments. Argument, window and provider restrictions still apply.
- `function.round.one_argument` (Supported) One-argument ROUND uses an explicit zero scale on SQL Server. Numeric result types and tie handling follow the target.
- `function.round_ties_to_even` (Rejected) SQL capability 'function.round_ties_to_even' is unavailable for Postgres.
- `function.row_number` (Supported) Core models ROW_NUMBER as a Window function with 0 to 0 arguments. Argument, window and provider restrictions still apply.
- `function.row_security_active` (Supported) Native-only ROW_SECURITY_ACTIVE accepts 1 argument(s). Types and semantics follow the server.
- `function.rowidtochar` (Rejected) SQL capability 'function.rowidtochar' is unavailable for Postgres.
- `function.rowidtonchar` (Rejected) SQL capability 'function.rowidtonchar' is unavailable for Postgres.
- `function.rpad` (Supported) Native-only RPAD accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.rtrim` (Supported) Core models RTRIM as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.scale` (Supported) Native-only SCALE accepts 1 argument(s). Types and semantics follow the server.
- `function.sec_to_time` (Rejected) SQL capability 'function.sec_to_time' is unavailable for Postgres.
- `function.session_user` (Rejected) SQL capability 'function.session_user' is unavailable for Postgres.
- `function.set_bit` (Supported) Native-only SET_BIT accepts 3 argument(s). Types and semantics follow the server.
- `function.set_byte` (Supported) Native-only SET_BYTE accepts 3 argument(s). Types and semantics follow the server.
- `function.set_masklen` (Supported) Native-only SET_MASKLEN accepts 2 argument(s). Types and semantics follow the server.
- `function.setweight` (Supported) Native-only SETWEIGHT accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.sha` (Rejected) SQL capability 'function.sha' is unavailable for Postgres.
- `function.sha1` (Rejected) SQL capability 'function.sha1' is unavailable for Postgres.
- `function.sha2` (Rejected) SQL capability 'function.sha2' is unavailable for Postgres.
- `function.sha224` (Rejected) SQL capability 'function.sha224' requires PostgreSQL 11.0+.
- `function.sha256` (Rejected) SQL capability 'function.sha256' requires PostgreSQL 11.0+.
- `function.sha384` (Rejected) SQL capability 'function.sha384' requires PostgreSQL 11.0+.
- `function.sha512` (Rejected) SQL capability 'function.sha512' requires PostgreSQL 11.0+.
- `function.shobj_description` (Supported) Native-only SHOBJ_DESCRIPTION accepts 2 argument(s). Types and semantics follow the server.
- `function.sign` (Supported) Native-only SIGN accepts 1 argument(s). Types and semantics follow the server.
- `function.similar_to_escape` (Supported) Native-only SIMILAR_TO_ESCAPE accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.sin` (Supported) Core models SIN as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.sind` (Supported) Native-only SIND accepts 1 argument(s). Types and semantics follow the server.
- `function.sinh` (Supported) Native-only SINH accepts 1 argument(s). Types and semantics follow the server.
- `function.skewness_pop` (Rejected) SQL capability 'function.skewness_pop' is unavailable for Postgres.
- `function.skewness_samp` (Rejected) SQL capability 'function.skewness_samp' is unavailable for Postgres.
- `function.slope` (Supported) Native-only SLOPE accepts 2 argument(s). Types and semantics follow the server.
- `function.soundex` (Rejected) SQL capability 'function.soundex' is unavailable for Postgres.
- `function.space` (Rejected) SQL capability 'function.space' is unavailable for Postgres.
- `function.split_part` (Supported) Native-only SPLIT_PART accepts 3 argument(s). Types and semantics follow the server.
- `function.sqlite_compileoption_get` (Rejected) SQL capability 'function.sqlite_compileoption_get' is unavailable for Postgres.
- `function.sqlite_compileoption_used` (Rejected) SQL capability 'function.sqlite_compileoption_used' is unavailable for Postgres.
- `function.sqlite_source_id` (Rejected) SQL capability 'function.sqlite_source_id' is unavailable for Postgres.
- `function.sqlite_version` (Rejected) SQL capability 'function.sqlite_version' is unavailable for Postgres.
- `function.sqrt` (Supported) Core models SQRT as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.square` (Rejected) SQL capability 'function.square' is unavailable for Postgres.
- `function.st_area` (Rejected) SQL capability 'function.st_area' is unavailable for Postgres.
- `function.st_asbinary` (Rejected) SQL capability 'function.st_asbinary' is unavailable for Postgres.
- `function.st_asgeojson` (Rejected) SQL capability 'function.st_asgeojson' is unavailable for Postgres.
- `function.st_astext` (Rejected) SQL capability 'function.st_astext' is unavailable for Postgres.
- `function.st_aswkb` (Rejected) SQL capability 'function.st_aswkb' is unavailable for Postgres.
- `function.st_aswkt` (Rejected) SQL capability 'function.st_aswkt' is unavailable for Postgres.
- `function.st_buffer` (Rejected) SQL capability 'function.st_buffer' is unavailable for Postgres.
- `function.st_buffer_strategy` (Rejected) SQL capability 'function.st_buffer_strategy' is unavailable for Postgres.
- `function.st_centroid` (Rejected) SQL capability 'function.st_centroid' is unavailable for Postgres.
- `function.st_collect` (Rejected) SQL capability 'function.st_collect' is unavailable for Postgres.
- `function.st_contains` (Rejected) SQL capability 'function.st_contains' is unavailable for Postgres.
- `function.st_convexhull` (Rejected) SQL capability 'function.st_convexhull' is unavailable for Postgres.
- `function.st_crosses` (Rejected) SQL capability 'function.st_crosses' is unavailable for Postgres.
- `function.st_difference` (Rejected) SQL capability 'function.st_difference' is unavailable for Postgres.
- `function.st_dimension` (Rejected) SQL capability 'function.st_dimension' is unavailable for Postgres.
- `function.st_disjoint` (Rejected) SQL capability 'function.st_disjoint' is unavailable for Postgres.
- `function.st_distance` (Rejected) SQL capability 'function.st_distance' is unavailable for Postgres.
- `function.st_distance_sphere` (Rejected) SQL capability 'function.st_distance_sphere' is unavailable for Postgres.
- `function.st_endpoint` (Rejected) SQL capability 'function.st_endpoint' is unavailable for Postgres.
- `function.st_envelope` (Rejected) SQL capability 'function.st_envelope' is unavailable for Postgres.
- `function.st_equals` (Rejected) SQL capability 'function.st_equals' is unavailable for Postgres.
- `function.st_exteriorring` (Rejected) SQL capability 'function.st_exteriorring' is unavailable for Postgres.
- `function.st_frechetdistance` (Rejected) SQL capability 'function.st_frechetdistance' is unavailable for Postgres.
- `function.st_geohash` (Rejected) SQL capability 'function.st_geohash' is unavailable for Postgres.
- `function.st_geomcollfromtext` (Rejected) SQL capability 'function.st_geomcollfromtext' is unavailable for Postgres.
- `function.st_geomcollfromtxt` (Rejected) SQL capability 'function.st_geomcollfromtxt' is unavailable for Postgres.
- `function.st_geomcollfromwkb` (Rejected) SQL capability 'function.st_geomcollfromwkb' is unavailable for Postgres.
- `function.st_geometrycollectionfromtext` (Rejected) SQL capability 'function.st_geometrycollectionfromtext' is unavailable for Postgres.
- `function.st_geometrycollectionfromwkb` (Rejected) SQL capability 'function.st_geometrycollectionfromwkb' is unavailable for Postgres.
- `function.st_geometryfromtext` (Rejected) SQL capability 'function.st_geometryfromtext' is unavailable for Postgres.
- `function.st_geometryfromwkb` (Rejected) SQL capability 'function.st_geometryfromwkb' is unavailable for Postgres.
- `function.st_geometryn` (Rejected) SQL capability 'function.st_geometryn' is unavailable for Postgres.
- `function.st_geometrytype` (Rejected) SQL capability 'function.st_geometrytype' is unavailable for Postgres.
- `function.st_geomfromgeojson` (Rejected) SQL capability 'function.st_geomfromgeojson' is unavailable for Postgres.
- `function.st_geomfromtext` (Rejected) SQL capability 'function.st_geomfromtext' is unavailable for Postgres.
- `function.st_geomfromwkb` (Rejected) SQL capability 'function.st_geomfromwkb' is unavailable for Postgres.
- `function.st_hausdorffdistance` (Rejected) SQL capability 'function.st_hausdorffdistance' is unavailable for Postgres.
- `function.st_interiorringn` (Rejected) SQL capability 'function.st_interiorringn' is unavailable for Postgres.
- `function.st_intersection` (Rejected) SQL capability 'function.st_intersection' is unavailable for Postgres.
- `function.st_intersects` (Rejected) SQL capability 'function.st_intersects' is unavailable for Postgres.
- `function.st_isclosed` (Rejected) SQL capability 'function.st_isclosed' is unavailable for Postgres.
- `function.st_isempty` (Rejected) SQL capability 'function.st_isempty' is unavailable for Postgres.
- `function.st_issimple` (Rejected) SQL capability 'function.st_issimple' is unavailable for Postgres.
- `function.st_isvalid` (Rejected) SQL capability 'function.st_isvalid' is unavailable for Postgres.
- `function.st_latfromgeohash` (Rejected) SQL capability 'function.st_latfromgeohash' is unavailable for Postgres.
- `function.st_latitude` (Rejected) SQL capability 'function.st_latitude' is unavailable for Postgres.
- `function.st_length` (Rejected) SQL capability 'function.st_length' is unavailable for Postgres.
- `function.st_linefromtext` (Rejected) SQL capability 'function.st_linefromtext' is unavailable for Postgres.
- `function.st_linefromwkb` (Rejected) SQL capability 'function.st_linefromwkb' is unavailable for Postgres.
- `function.st_lineinterpolatepoint` (Rejected) SQL capability 'function.st_lineinterpolatepoint' is unavailable for Postgres.
- `function.st_lineinterpolatepoints` (Rejected) SQL capability 'function.st_lineinterpolatepoints' is unavailable for Postgres.
- `function.st_linestringfromtext` (Rejected) SQL capability 'function.st_linestringfromtext' is unavailable for Postgres.
- `function.st_linestringfromwkb` (Rejected) SQL capability 'function.st_linestringfromwkb' is unavailable for Postgres.
- `function.st_longfromgeohash` (Rejected) SQL capability 'function.st_longfromgeohash' is unavailable for Postgres.
- `function.st_longitude` (Rejected) SQL capability 'function.st_longitude' is unavailable for Postgres.
- `function.st_makeenvelope` (Rejected) SQL capability 'function.st_makeenvelope' is unavailable for Postgres.
- `function.st_mlinefromtext` (Rejected) SQL capability 'function.st_mlinefromtext' is unavailable for Postgres.
- `function.st_mlinefromwkb` (Rejected) SQL capability 'function.st_mlinefromwkb' is unavailable for Postgres.
- `function.st_mpointfromtext` (Rejected) SQL capability 'function.st_mpointfromtext' is unavailable for Postgres.
- `function.st_mpointfromwkb` (Rejected) SQL capability 'function.st_mpointfromwkb' is unavailable for Postgres.
- `function.st_mpolyfromtext` (Rejected) SQL capability 'function.st_mpolyfromtext' is unavailable for Postgres.
- `function.st_mpolyfromwkb` (Rejected) SQL capability 'function.st_mpolyfromwkb' is unavailable for Postgres.
- `function.st_multilinestringfromtext` (Rejected) SQL capability 'function.st_multilinestringfromtext' is unavailable for Postgres.
- `function.st_multilinestringfromwkb` (Rejected) SQL capability 'function.st_multilinestringfromwkb' is unavailable for Postgres.
- `function.st_multipointfromtext` (Rejected) SQL capability 'function.st_multipointfromtext' is unavailable for Postgres.
- `function.st_multipointfromwkb` (Rejected) SQL capability 'function.st_multipointfromwkb' is unavailable for Postgres.
- `function.st_multipolygonfromtext` (Rejected) SQL capability 'function.st_multipolygonfromtext' is unavailable for Postgres.
- `function.st_multipolygonfromwkb` (Rejected) SQL capability 'function.st_multipolygonfromwkb' is unavailable for Postgres.
- `function.st_numgeometries` (Rejected) SQL capability 'function.st_numgeometries' is unavailable for Postgres.
- `function.st_numinteriorring` (Rejected) SQL capability 'function.st_numinteriorring' is unavailable for Postgres.
- `function.st_numinteriorrings` (Rejected) SQL capability 'function.st_numinteriorrings' is unavailable for Postgres.
- `function.st_numpoints` (Rejected) SQL capability 'function.st_numpoints' is unavailable for Postgres.
- `function.st_overlaps` (Rejected) SQL capability 'function.st_overlaps' is unavailable for Postgres.
- `function.st_pointatdistance` (Rejected) SQL capability 'function.st_pointatdistance' is unavailable for Postgres.
- `function.st_pointfromgeohash` (Rejected) SQL capability 'function.st_pointfromgeohash' is unavailable for Postgres.
- `function.st_pointfromtext` (Rejected) SQL capability 'function.st_pointfromtext' is unavailable for Postgres.
- `function.st_pointfromwkb` (Rejected) SQL capability 'function.st_pointfromwkb' is unavailable for Postgres.
- `function.st_pointn` (Rejected) SQL capability 'function.st_pointn' is unavailable for Postgres.
- `function.st_polyfromtext` (Rejected) SQL capability 'function.st_polyfromtext' is unavailable for Postgres.
- `function.st_polyfromwkb` (Rejected) SQL capability 'function.st_polyfromwkb' is unavailable for Postgres.
- `function.st_polygonfromtext` (Rejected) SQL capability 'function.st_polygonfromtext' is unavailable for Postgres.
- `function.st_polygonfromwkb` (Rejected) SQL capability 'function.st_polygonfromwkb' is unavailable for Postgres.
- `function.st_simplify` (Rejected) SQL capability 'function.st_simplify' is unavailable for Postgres.
- `function.st_srid` (Rejected) SQL capability 'function.st_srid' is unavailable for Postgres.
- `function.st_startpoint` (Rejected) SQL capability 'function.st_startpoint' is unavailable for Postgres.
- `function.st_swapxy` (Rejected) SQL capability 'function.st_swapxy' is unavailable for Postgres.
- `function.st_symdifference` (Rejected) SQL capability 'function.st_symdifference' is unavailable for Postgres.
- `function.st_touches` (Rejected) SQL capability 'function.st_touches' is unavailable for Postgres.
- `function.st_transform` (Rejected) SQL capability 'function.st_transform' is unavailable for Postgres.
- `function.st_union` (Rejected) SQL capability 'function.st_union' is unavailable for Postgres.
- `function.st_validate` (Rejected) SQL capability 'function.st_validate' is unavailable for Postgres.
- `function.st_within` (Rejected) SQL capability 'function.st_within' is unavailable for Postgres.
- `function.st_x` (Rejected) SQL capability 'function.st_x' is unavailable for Postgres.
- `function.st_y` (Rejected) SQL capability 'function.st_y' is unavailable for Postgres.
- `function.standard_hash` (Rejected) SQL capability 'function.standard_hash' is unavailable for Postgres.
- `function.starts_with` (Supported) Native-only STARTS_WITH accepts 2 argument(s). Types and semantics follow the server.
- `function.statement_digest` (Rejected) SQL capability 'function.statement_digest' is unavailable for Postgres.
- `function.statement_digest_text` (Rejected) SQL capability 'function.statement_digest_text' is unavailable for Postgres.
- `function.statement_timestamp` (Supported) Native-only STATEMENT_TIMESTAMP accepts 0 argument(s). Types and semantics follow the server.
- `function.stats_mode` (Rejected) SQL capability 'function.stats_mode' is unavailable for Postgres.
- `function.std` (Rejected) SQL capability 'function.std' is unavailable for Postgres.
- `function.stddev` (Supported) Native-only STDDEV accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.stddev_pop` (Supported) Native-only STDDEV_POP accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.stddev_samp` (Supported) Native-only STDDEV_SAMP accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.stdev` (Rejected) SQL capability 'function.stdev' is unavailable for Postgres.
- `function.stdevp` (Rejected) SQL capability 'function.stdevp' is unavailable for Postgres.
- `function.str_to_date` (Rejected) SQL capability 'function.str_to_date' is unavailable for Postgres.
- `function.strcmp` (Rejected) SQL capability 'function.strcmp' is unavailable for Postgres.
- `function.strftime` (Rejected) SQL capability 'function.strftime' is unavailable for Postgres.
- `function.string_escape` (Rejected) SQL capability 'function.string_escape' is unavailable for Postgres.
- `function.string_to_array` (Supported) Native-only STRING_TO_ARRAY accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.strip` (Supported) Native-only STRIP accepts 1 argument(s). Types and semantics follow the server.
- `function.stuff` (Rejected) SQL capability 'function.stuff' is unavailable for Postgres.
- `function.subdate` (Rejected) SQL capability 'function.subdate' is unavailable for Postgres.
- `function.substr` (Supported) Native-only SUBSTR accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.substr2` (Rejected) SQL capability 'function.substr2' is unavailable for Postgres.
- `function.substr4` (Rejected) SQL capability 'function.substr4' is unavailable for Postgres.
- `function.substrb` (Rejected) SQL capability 'function.substrb' is unavailable for Postgres.
- `function.substrc` (Rejected) SQL capability 'function.substrc' is unavailable for Postgres.
- `function.substring` (Supported) Native-only SUBSTRING accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.substring_index` (Rejected) SQL capability 'function.substring_index' is unavailable for Postgres.
- `function.subtime` (Rejected) SQL capability 'function.subtime' is unavailable for Postgres.
- `function.subtype` (Rejected) SQL capability 'function.subtype' is unavailable for Postgres.
- `function.sum` (Supported) Core models SUM as a Aggregate function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.sys_context` (Rejected) SQL capability 'function.sys_context' is unavailable for Postgres.
- `function.sys_extract_utc` (Rejected) SQL capability 'function.sys_extract_utc' is unavailable for Postgres.
- `function.sys_guid` (Rejected) SQL capability 'function.sys_guid' is unavailable for Postgres.
- `function.system_user` (Rejected) SQL capability 'function.system_user' is unavailable for Postgres.
- `function.tan` (Supported) Core models TAN as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.tand` (Supported) Native-only TAND accepts 1 argument(s). Types and semantics follow the server.
- `function.tanh` (Supported) Native-only TANH accepts 1 argument(s). Types and semantics follow the server.
- `function.text` (Supported) Native-only TEXT accepts 1 argument(s). Types and semantics follow the server.
- `function.text_larger` (Supported) Native-only TEXT_LARGER accepts 2 argument(s). Types and semantics follow the server.
- `function.text_smaller` (Supported) Native-only TEXT_SMALLER accepts 2 argument(s). Types and semantics follow the server.
- `function.textlen` (Supported) Native-only TEXTLEN accepts 1 argument(s). Types and semantics follow the server.
- `function.time` (Rejected) SQL capability 'function.time' is unavailable for Postgres.
- `function.time_format` (Rejected) SQL capability 'function.time_format' is unavailable for Postgres.
- `function.time_larger` (Supported) Native-only TIME_LARGER accepts 2 argument(s). Types and semantics follow the server.
- `function.time_smaller` (Supported) Native-only TIME_SMALLER accepts 2 argument(s). Types and semantics follow the server.
- `function.time_to_sec` (Rejected) SQL capability 'function.time_to_sec' is unavailable for Postgres.
- `function.timediff` (Rejected) SQL capability 'function.timediff' is unavailable for Postgres.
- `function.timeofday` (Supported) Native-only TIMEOFDAY accepts 0 argument(s). Types and semantics follow the server.
- `function.timestamp` (Supported) Native-only TIMESTAMP accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.timestamp_larger` (Supported) Native-only TIMESTAMP_LARGER accepts 2 argument(s). Types and semantics follow the server.
- `function.timestamp_smaller` (Supported) Native-only TIMESTAMP_SMALLER accepts 2 argument(s). Types and semantics follow the server.
- `function.timestamptz` (Supported) Native-only TIMESTAMPTZ accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.timestamptz_larger` (Supported) Native-only TIMESTAMPTZ_LARGER accepts 2 argument(s). Types and semantics follow the server.
- `function.timestamptz_smaller` (Supported) Native-only TIMESTAMPTZ_SMALLER accepts 2 argument(s). Types and semantics follow the server.
- `function.timetz_larger` (Supported) Native-only TIMETZ_LARGER accepts 2 argument(s). Types and semantics follow the server.
- `function.timetz_smaller` (Supported) Native-only TIMETZ_SMALLER accepts 2 argument(s). Types and semantics follow the server.
- `function.timezone` (Supported) Native-only TIMEZONE accepts 2 argument(s). Types and semantics follow the server.
- `function.to_ascii` (Supported) Native-only TO_ASCII accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.to_base64` (Rejected) SQL capability 'function.to_base64' is unavailable for Postgres.
- `function.to_bin` (Rejected) SQL capability 'function.to_bin' requires PostgreSQL 17.0+.
- `function.to_binary_double` (Rejected) SQL capability 'function.to_binary_double' is unavailable for Postgres.
- `function.to_binary_float` (Rejected) SQL capability 'function.to_binary_float' is unavailable for Postgres.
- `function.to_blob` (Rejected) SQL capability 'function.to_blob' is unavailable for Postgres.
- `function.to_boolean` (Rejected) SQL capability 'function.to_boolean' is unavailable for Postgres.
- `function.to_char` (Supported) Native-only TO_CHAR accepts 2 argument(s). Types and semantics follow the server.
- `function.to_clob` (Rejected) SQL capability 'function.to_clob' is unavailable for Postgres.
- `function.to_days` (Rejected) SQL capability 'function.to_days' is unavailable for Postgres.
- `function.to_dsinterval` (Rejected) SQL capability 'function.to_dsinterval' is unavailable for Postgres.
- `function.to_hex` (Supported) Native-only TO_HEX accepts 1 argument(s). Types and semantics follow the server.
- `function.to_json` (Supported) Native-only TO_JSON accepts 1 argument(s). Types and semantics follow the server.
- `function.to_jsonb` (Supported) Native-only TO_JSONB accepts 1 argument(s). Types and semantics follow the server.
- `function.to_multi_byte` (Rejected) SQL capability 'function.to_multi_byte' is unavailable for Postgres.
- `function.to_nchar` (Rejected) SQL capability 'function.to_nchar' is unavailable for Postgres.
- `function.to_nclob` (Rejected) SQL capability 'function.to_nclob' is unavailable for Postgres.
- `function.to_number` (Supported) Native-only TO_NUMBER accepts 2 argument(s). Types and semantics follow the server.
- `function.to_oct` (Rejected) SQL capability 'function.to_oct' requires PostgreSQL 17.0+.
- `function.to_regclass` (Supported) Native-only TO_REGCLASS accepts 1 argument(s). Types and semantics follow the server.
- `function.to_regcollation` (Supported) Native-only TO_REGCOLLATION accepts 1 argument(s). Types and semantics follow the server.
- `function.to_regnamespace` (Supported) Native-only TO_REGNAMESPACE accepts 1 argument(s). Types and semantics follow the server.
- `function.to_regoper` (Supported) Native-only TO_REGOPER accepts 1 argument(s). Types and semantics follow the server.
- `function.to_regoperator` (Supported) Native-only TO_REGOPERATOR accepts 1 argument(s). Types and semantics follow the server.
- `function.to_regproc` (Supported) Native-only TO_REGPROC accepts 1 argument(s). Types and semantics follow the server.
- `function.to_regprocedure` (Supported) Native-only TO_REGPROCEDURE accepts 1 argument(s). Types and semantics follow the server.
- `function.to_regrole` (Supported) Native-only TO_REGROLE accepts 1 argument(s). Types and semantics follow the server.
- `function.to_regtype` (Supported) Native-only TO_REGTYPE accepts 1 argument(s). Types and semantics follow the server.
- `function.to_regtypemod` (Rejected) SQL capability 'function.to_regtypemod' requires PostgreSQL 16.0+.
- `function.to_seconds` (Rejected) SQL capability 'function.to_seconds' is unavailable for Postgres.
- `function.to_single_byte` (Rejected) SQL capability 'function.to_single_byte' is unavailable for Postgres.
- `function.to_timestamp` (Supported) Native-only TO_TIMESTAMP accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.to_timestamp_tz` (Rejected) SQL capability 'function.to_timestamp_tz' is unavailable for Postgres.
- `function.to_tsquery` (Supported) Native-only TO_TSQUERY accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.to_tsvector` (Supported) Native-only TO_TSVECTOR accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.to_utc_timestamp_tz` (Rejected) SQL capability 'function.to_utc_timestamp_tz' is unavailable for Postgres.
- `function.to_yminterval` (Rejected) SQL capability 'function.to_yminterval' is unavailable for Postgres.
- `function.total` (Rejected) SQL capability 'function.total' is unavailable for Postgres.
- `function.total_changes` (Rejected) SQL capability 'function.total_changes' is unavailable for Postgres.
- `function.totalorder` (Rejected) SQL capability 'function.totalorder' is unavailable for Postgres.
- `function.transaction_timestamp` (Supported) Native-only TRANSACTION_TIMESTAMP accepts 0 argument(s). Types and semantics follow the server.
- `function.translate` (Supported) Native-only TRANSLATE accepts 3 argument(s). Types and semantics follow the server.
- `function.trim` (Supported) Core models TRIM as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.trim_array` (Supported) Native-only TRIM_ARRAY accepts 2 argument(s). Types and semantics follow the server.
- `function.trim_scale` (Supported) Native-only TRIM_SCALE accepts 1 argument(s). Types and semantics follow the server.
- `function.trunc` (Supported) Native-only TRUNC accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.ts_delete` (Supported) Native-only TS_DELETE accepts 2 argument(s). Types and semantics follow the server.
- `function.ts_headline` (Supported) Native-only TS_HEADLINE accepts 2 to 4 argument(s). Types and semantics follow the server.
- `function.ts_rank` (Supported) Native-only TS_RANK accepts 2 to 4 argument(s). Types and semantics follow the server.
- `function.ts_rank_cd` (Supported) Native-only TS_RANK_CD accepts 2 to 4 argument(s). Types and semantics follow the server.
- `function.tsmultirange` (Rejected) SQL capability 'function.tsmultirange' requires PostgreSQL 14.0+.
- `function.tsquery_phrase` (Supported) Native-only TSQUERY_PHRASE accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.tsrange` (Supported) Native-only TSRANGE accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.tsrange_subdiff` (Supported) Native-only TSRANGE_SUBDIFF accepts 2 argument(s). Types and semantics follow the server.
- `function.tstzmultirange` (Rejected) SQL capability 'function.tstzmultirange' requires PostgreSQL 14.0+.
- `function.tstzrange` (Supported) Native-only TSTZRANGE accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.tstzrange_subdiff` (Supported) Native-only TSTZRANGE_SUBDIFF accepts 2 argument(s). Types and semantics follow the server.
- `function.tsvector_to_array` (Supported) Native-only TSVECTOR_TO_ARRAY accepts 1 argument(s). Types and semantics follow the server.
- `function.txid_current_snapshot` (Supported) Native-only TXID_CURRENT_SNAPSHOT accepts 0 argument(s). Types and semantics follow the server.
- `function.txid_snapshot_xmax` (Supported) Native-only TXID_SNAPSHOT_XMAX accepts 1 argument(s). Types and semantics follow the server.
- `function.txid_snapshot_xmin` (Supported) Native-only TXID_SNAPSHOT_XMIN accepts 1 argument(s). Types and semantics follow the server.
- `function.txid_visible_in_snapshot` (Supported) Native-only TXID_VISIBLE_IN_SNAPSHOT accepts 2 argument(s). Types and semantics follow the server.
- `function.typeof` (Rejected) SQL capability 'function.typeof' is unavailable for Postgres.
- `function.tz_offset` (Rejected) SQL capability 'function.tz_offset' is unavailable for Postgres.
- `function.ucase` (Rejected) SQL capability 'function.ucase' is unavailable for Postgres.
- `function.uncompress` (Rejected) SQL capability 'function.uncompress' is unavailable for Postgres.
- `function.uncompressed_length` (Rejected) SQL capability 'function.uncompressed_length' is unavailable for Postgres.
- `function.unhex` (Rejected) SQL capability 'function.unhex' is unavailable for Postgres.
- `function.unicode` (Rejected) SQL capability 'function.unicode' is unavailable for Postgres.
- `function.unicode_assigned` (Rejected) SQL capability 'function.unicode_assigned' requires PostgreSQL 17.0+.
- `function.unicode_char` (Rejected) SQL capability 'function.unicode_char' is unavailable for Postgres.
- `function.unicode_val` (Rejected) SQL capability 'function.unicode_val' is unavailable for Postgres.
- `function.unicode_version` (Rejected) SQL capability 'function.unicode_version' requires PostgreSQL 17.0+.
- `function.unistr` (Rejected) SQL capability 'function.unistr' requires PostgreSQL 14.0+.
- `function.unistr_quote` (Rejected) SQL capability 'function.unistr_quote' is unavailable for Postgres.
- `function.unix_timestamp` (Rejected) SQL capability 'function.unix_timestamp' is unavailable for Postgres.
- `function.unixepoch` (Rejected) SQL capability 'function.unixepoch' is unavailable for Postgres.
- `function.unlikely` (Rejected) SQL capability 'function.unlikely' is unavailable for Postgres.
- `function.updatexml` (Rejected) SQL capability 'function.updatexml' is unavailable for Postgres.
- `function.upper` (Supported) Core models UPPER as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.upper_inc` (Supported) Native-only UPPER_INC accepts 1 argument(s). Types and semantics follow the server.
- `function.upper_inf` (Supported) Native-only UPPER_INF accepts 1 argument(s). Types and semantics follow the server.
- `function.userenv` (Rejected) SQL capability 'function.userenv' is unavailable for Postgres.
- `function.uuid` (Rejected) SQL capability 'function.uuid' is unavailable for Postgres.
- `function.uuid_extract_timestamp` (Rejected) SQL capability 'function.uuid_extract_timestamp' requires PostgreSQL 17.0+.
- `function.uuid_extract_version` (Rejected) SQL capability 'function.uuid_extract_version' requires PostgreSQL 17.0+.
- `function.uuid_short` (Rejected) SQL capability 'function.uuid_short' is unavailable for Postgres.
- `function.uuid_to_bin` (Rejected) SQL capability 'function.uuid_to_bin' is unavailable for Postgres.
- `function.uuid_to_char` (Rejected) SQL capability 'function.uuid_to_char' is unavailable for Postgres.
- `function.uuid_to_raw` (Rejected) SQL capability 'function.uuid_to_raw' is unavailable for Postgres.
- `function.validate_password_strength` (Rejected) SQL capability 'function.validate_password_strength' is unavailable for Postgres.
- `function.var` (Rejected) SQL capability 'function.var' is unavailable for Postgres.
- `function.var_pop` (Supported) Native-only VAR_POP accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.var_samp` (Supported) Native-only VAR_SAMP accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.variance` (Supported) Native-only VARIANCE accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.varp` (Rejected) SQL capability 'function.varp' is unavailable for Postgres.
- `function.vector` (Rejected) SQL capability 'function.vector' is unavailable for Postgres.
- `function.vector_dimension_count` (Rejected) SQL capability 'function.vector_dimension_count' is unavailable for Postgres.
- `function.vector_dimension_format` (Rejected) SQL capability 'function.vector_dimension_format' is unavailable for Postgres.
- `function.vector_distance` (Rejected) SQL capability 'function.vector_distance' is unavailable for Postgres.
- `function.vector_norm` (Rejected) SQL capability 'function.vector_norm' is unavailable for Postgres.
- `function.vector_serialize` (Rejected) SQL capability 'function.vector_serialize' is unavailable for Postgres.
- `function.version` (Supported) Native-only VERSION accepts 0 argument(s). Types and semantics follow the server.
- `function.vsize` (Rejected) SQL capability 'function.vsize' is unavailable for Postgres.
- `function.websearch_to_tsquery` (Supported) Native-only WEBSEARCH_TO_TSQUERY accepts 1 to 2 argument(s). Types and semantics follow the server.
- `function.weekday` (Rejected) SQL capability 'function.weekday' is unavailable for Postgres.
- `function.weekofyear` (Rejected) SQL capability 'function.weekofyear' is unavailable for Postgres.
- `function.width` (Supported) Native-only WIDTH accepts 1 argument(s). Types and semantics follow the server.
- `function.width_bucket` (Supported) Native-only WIDTH_BUCKET accepts 4 argument(s). Types and semantics follow the server.
- `function.xid` (Supported) Native-only XID accepts 1 argument(s). Types and semantics follow the server.
- `function.xid8_larger` (Supported) Native-only XID8_LARGER accepts 2 argument(s). Types and semantics follow the server.
- `function.xid8_smaller` (Supported) Native-only XID8_SMALLER accepts 2 argument(s). Types and semantics follow the server.
- `function.xml` (Supported) Native-only XML accepts 1 argument(s). Types and semantics follow the server.
- `function.xml_is_well_formed` (Supported) Native-only XML_IS_WELL_FORMED accepts 1 argument(s). Types and semantics follow the server.
- `function.xml_is_well_formed_content` (Supported) Native-only XML_IS_WELL_FORMED_CONTENT accepts 1 argument(s). Types and semantics follow the server.
- `function.xml_is_well_formed_document` (Supported) Native-only XML_IS_WELL_FORMED_DOCUMENT accepts 1 argument(s). Types and semantics follow the server.
- `function.xmlagg` (Supported) Native-only XMLAGG accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.xmlcdata` (Rejected) SQL capability 'function.xmlcdata' is unavailable for Postgres.
- `function.xmlcomment` (Supported) Native-only XMLCOMMENT accepts 1 argument(s). Types and semantics follow the server.
- `function.xmlconcat` (Rejected) SQL capability 'function.xmlconcat' is unavailable for Postgres.
- `function.xmltext` (Supported) Native-only XMLTEXT accepts 1 argument(s). Types and semantics follow the server.
- `function.xpath` (Supported) Native-only XPATH accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.xpath_exists` (Supported) Native-only XPATH_EXISTS accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.yearweek` (Rejected) SQL capability 'function.yearweek' is unavailable for Postgres.
- `function.zeroblob` (Rejected) SQL capability 'function.zeroblob' is unavailable for Postgres.
- `join.full` (Translated) FULL JOIN follows provider capability rules.
- `join.natural` (Translated) NATURAL JOIN implicit common-column semantics are preserved natively; Core does not invent or expand the schema-dependent predicate.
- `join.right` (Translated) RIGHT JOIN follows provider capability rules.
- `join.using` (Translated) Named-column JOIN ... USING is represented explicitly in the Core AST and emitted natively for PostgreSQL, MySQL, SQLite, Oracle, and Firebird.
- `json.extract` (Translated) Portable JSON extraction is provider-gated.
- `json.operator.mysql_arrow` (Rejected) MySQL JSON -> source spelling is not valid for this provider.
- `json.operator.mysql_unquoted_arrow` (Rejected) MySQL 5.7.13+ source and target profiles preserve native JSON_UNQUOTE(JSON_EXTRACT(column, constant path)) text semantics; cross-provider lowering remains rejected.
- `json.operator.postgres_arrow` (Supported) PostgreSQL JSON -> / ->> preserve native json/jsonb versus text result semantics through a dedicated closed AST node. Property and signed 32-bit array selectors are parameterized; cross-provider lowering remains fail-closed.
- `json.path.array_index_extract` (Translated) Constant non-negative array indexes in JSON extraction paths are represented as typed path segments and lower to PostgreSQL JSONB_EXTRACT_PATH or native JSON_EXTRACT.
- `json.path.simple` (Translated) Portable JSON paths require constant paths beginning at $. Simple property chains remain portable wherever the enclosing JSON operation is supported.
- `json.set` (Translated) Portable JSON mutation is provider-gated. Array-index mutation remains fail-closed because missing/out-of-range update semantics differ across providers.
- `numeric.decimal_extended` (Translated) Extended exact decimal values use the provider exact-numeric contract.
- `operator.ilike` (Supported) Core preserves PostgreSQL ILIKE only for PostgreSQL targets.
- `operator.is_distinct_from` (Supported) Canonical null-safe distinct comparison is emitted with native IS [NOT] DISTINCT FROM syntax.
- `ordering.nulls` (Supported) NULLS FIRST/LAST is emitted natively.
- `ordering.ordinal` (Translated) Statement ORDER BY output positions are typed ordinals.
- `parameter.unbound` (Rejected) Unbound SQL parameters are rejected.
- `provider.source_profile` (Supported) Raw SQL compilation accepts a separate optional source runtime profile for session-dependent and version-dependent source semantics. The source profile provider must match the parsed source dialect and never authorizes target capabilities. MySQL source || is resolved as concatenation only when PIPES_AS_CONCAT or ANSI is explicitly declared; MySQL double-quoted identifiers are accepted only when ANSI_QUOTES or ANSI is explicitly declared. MySQL backslash-containing single-quoted strings and quoted identifiers use ordinary-character semantics only when NO_BACKSLASH_ESCAPES is explicitly declared; ANSI does not imply NO_BACKSLASH_ESCAPES. Under NO_BACKSLASH_ESCAPES, raw MySQL LIKE is accepted only when the source declares an explicit single-character ESCAPE clause; omitting that contract remains fail-closed rather than guessing pattern escape semantics. Raw SQL Server || source spelling remains fail-closed, including SQL Server 2025, until the Core source parser has an explicit T-SQL 17.x precedence/grammar contract. Raw SQLite RIGHT/FULL OUTER JOIN requires source ServerVersion 3.39+, raw SQLite ON CONFLICT UPSERT requires source ServerVersion 3.24+, raw SQLite RETURNING requires source ServerVersion 3.35+, and portable multi-row Firebird DSQL RETURNING requires source ServerVersion 5.0+. Absent or unrelated modes and versions remain fail-closed rather than guessing runtime semantics.
- `provider.target_profile` (Supported) Core accepts optional target runtime metadata including server version, compatibility level, session modes, and session settings. Undeclared target-profile-dependent capabilities remain fail-closed; SQL Server REGEXP_LIKE is enabled only by a declared target profile at compatibility level 170+, SQL Server canonical string concatenation requires runtime proof (ServerVersion 17.x with compatibility level 170+ emits native ||; ServerVersion 14.x+ or an explicit CONCAT_NULL_YIELDS_NULL=ON contract uses +), SQLite RIGHT/FULL OUTER JOIN requires ServerVersion 3.39+, SQLite deterministic ON CONFLICT UPSERT requires ServerVersion 3.24+, SQLite DML RETURNING requires ServerVersion 3.35+, portable multi-row Firebird DSQL RETURNING requires ServerVersion 5.0+, and conditional MySQL assured ON DUPLICATE KEY UPDATE lowering requires ServerVersion 8.0.19+ so Core can use proposed-row aliases instead of deprecated VALUES(column).
- `provider.unique_key_metadata` (Supported) Provider metadata readers inventory PRIMARY and UNIQUE conflict sources across PostgreSQL, MySQL, SQLite, SQL Server, Oracle, and Firebird. Simple enforced full-column keys are distinguishable from partial, expression/computed, prefix, disabled/invalid, or otherwise richer key shapes, and richer enforced keys remain visible instead of being filtered out. This metadata is an assurance prerequisite only; it does not by itself authorize a SQL lowering.
- `regex.match` (Translated) REGEXP_LIKE semantics are translated to provider-native regex syntax.
- `select.apply_join` (Rejected) SQL capability 'select.apply_join' has no proven native syntax for Postgres.
- `select.basic` (Translated) SELECT/WHERE/GROUP BY/HAVING/ORDER BY and JOIN are represented structurally.
- `select.cte_definition_local` (Translated) A CTE body may declare its own local WITH scope. Core recursively validates and renders each nested scope directly from the canonical AST without hoisting local definitions. Same-name shadowing, positional binding order, and local set-operation bodies with outer ORDER BY/LIMIT/OFFSET are preserved; CTE definitions have no parent correlation scope in the Core binder.
- `select.cte_derived` (Translated) Derived-table-local CTEs preserve lexical scope.
- `select.cte_scalar_root` (Translated) Scalar and EXISTS root CTE set queries preserve correlated outer references, combined output name ordering, and output ordinal ordering.
- `select.cte_scope` (Rejected) For PostgreSQL, MySQL, and SQLite scalar/EXISTS root CTE set queries, Core preserves correlated outer scope for outer ORDER BY/LIMIT/OFFSET when ORDER BY references only combined output names or output ordinals. Richer set-result ORDER BY expressions remain fail-closed because removing the generated _set wrapper is not yet proven scope- and ordering-equivalent for those expressions. Provider-specific nested-WITH support is declared separately by select.cte_derived, select.cte_set_branch, select.cte_scalar_root, and select.cte_definition_local.
- `select.cte_set` (Translated) Root CTEs and set operations are represented structurally.
- `select.cte_set_branch` (Translated) Set-operation branch CTEs preserve lexical scope.
- `select.distinct_on` (Supported) PostgreSQL DISTINCT ON expressions are represented structurally, bound and validated with the SELECT scope, and emitted natively.
- `select.fetch_percent` (Rejected) SQL capability 'select.fetch_percent' has no proven native or semantics-preserving lowering for Postgres.
- `select.fetch_with_ties` (Supported) PostgreSQL 13+ FETCH ... WITH TIES is represented explicitly in the canonical Query, requires ORDER BY, and is emitted natively. An explicitly declared target older than 13.0 is rejected.
- `select.lateral_derived` (Supported) PostgreSQL 9.3+ LATERAL derived subqueries are represented explicitly. Only LATERAL sources may reference preceding FROM items; ordinary derived tables remain independent.
- `select.pivot` (Rejected) PIVOT and UNPIVOT are native only to SQL Server and Oracle.
- `select.recursive_cte` (Supported) PostgreSQL 8.4+ WITH RECURSIVE scope is represented explicitly. Self-reference is admitted only as one direct source in a single anchor UNION/UNION ALL recursive term.
- `select.row_limit` (Translated) Structured Core row-count limits are translated to provider-native target syntax. Raw LIMIT spelling is accepted only for PostgreSQL, MySQL, and SQLite source dialects. PostgreSQL LIMIT ALL is canonicalized to no row-count limit, including LIMIT ALL OFFSET n where only the offset remains; MySQL and SQLite reject LIMIT ALL. MySQL and SQLite additionally accept native LIMIT offset,row_count and canonicalize the first integer to OFFSET and the second to LIMIT; PostgreSQL comma-form LIMIT is rejected. Raw bare OFFSET remains valid PostgreSQL syntax; MySQL and SQLite accept OFFSET only after LIMIT, and comma-form LIMIT cannot be combined with a separate OFFSET clause. PostgreSQL, Oracle, and Firebird raw source may use the modeled SQL-standard integer OFFSET ... ROW(S) and FETCH FIRST/NEXT ... ROW(S) ONLY forms, including FETCH without OFFSET; PostgreSQL may omit ROW/ROWS after OFFSET and may omit the FETCH count, which canonicalizes to one row. Explicit LIMIT and FETCH clauses remain mutually exclusive at the raw source boundary, including LIMIT ALL, matching PostgreSQL's alternative-syntax grammar. SQL Server raw OFFSET/FETCH requires statement-level ORDER BY, FETCH requires a preceding OFFSET, and TOP cannot share the same query scope. Oracle FETCH ... PERCENT is modeled separately by select.fetch_percent as a typed native percentage; percentage expressions beyond numeric literals and non-integer row-count expressions remain fail-closed. FETCH ... WITH TIES is modeled separately by select.fetch_with_ties because its result cardinality can exceed the FETCH count.
- `select.singleton` (Translated) SELECT without FROM preserves singleton-row semantics.
- `select.tablesample` (Supported) Native base-table sampling with a literal size. Oracle uses SAMPLE. MySQL requires HeatWave.
- `select.unpivot` (Rejected) PIVOT and UNPIVOT are native only to SQL Server and Oracle.
- `set.except_all` (Supported) PostgreSQL EXCEPT ALL duplicate-preserving semantics are represented explicitly and rendered natively.
- `set.intersect_all` (Supported) PostgreSQL INTERSECT ALL duplicate-preserving semantics are represented explicitly and rendered natively.
- `temporal.current_keywords` (Supported) CURRENT_DATE/TIME/TIMESTAMP use provider translation where required.
- `temporal.date_arithmetic` (Translated) Date-add units DAY, WEEK, MONTH, QUARTER, YEAR, HOUR, MINUTE, and SECOND are typed in the closed F# AST. PostgreSQL, MySQL, SQL Server, and Firebird have declared lowering for all eight units. Oracle and SQLite currently admit DAY, WEEK, HOUR, MINUTE, and SECOND only; MONTH, QUARTER, and YEAR remain fail-closed because Oracle YEAR-TO-MONTH interval arithmetic can reject invalid rollover dates while SQLite defaults to ceiling rollover and its semantics-preserving floor modifier requires a separately proven SQLite 3.46+ target profile. Raw source grammar includes SQL Server/Firebird DATEADD, MySQL TIMESTAMPADD, SQL Server DATEPART, PostgreSQL DATE_PART, and the existing DATEDIFF families. Cross-provider non-DAY date difference remains fail-closed because provider boundary-counting semantics are not proven equivalent.
- `temporal.date_format` (Translated) Date formatting uses declared provider lowering.
- `temporal.date_only` (Rejected) MySQL DATE(expr) cross-dialect lowering remains fail-closed because untyped string coercion semantics are not proven equivalent.
- `temporal.date_part.clock` (Supported) HOUR, MINUTE, and SECOND are represented canonically. PostgreSQL, MySQL, SQL Server, SQLite, and Firebird have declared target lowering; Firebird uses native EXTRACT with a TIME cast to preserve clock values up to native fractional-second precision. Oracle remains target-gated until operand temporal-type semantics are proven.
- `temporal.date_part.day_of_year` (Supported) PostgreSQL DOY is one-based (1..366); Firebird YEARDAY is zero-based (0..365). Firebird/PostgreSQL cross-targets use bounded SMALLINT +1/-1, while MySQL DAYOFYEAR, SQLite integer-cast STRFTIME('%j') and SQL Server DATEPART(DAYOFYEAR, CAST(value AS DATE)) preserve the source meaning (subtracting one for YEARDAY). Oracle uses TO_NUMBER(TO_CHAR(CAST(value AS DATE), 'DDD', 'NLS_CALENDAR=Gregorian')), subtracting one for YEARDAY. The date operand is emitted once; source grammar remains unchanged.
- `temporal.date_part.iso_week` (Supported) PostgreSQL and Firebird EXTRACT(WEEK), PostgreSQL DATE_PART('week', value), and SQL Server DATEPART(ISO_WEEK/ISOWK/ISOWW, value) use ISO-8601 Monday-first weeks 1..53. MySQL target emits WEEK(date,3), never session-default WEEK; SQLite derives the ordinal week number from the ISO week's Thursday via integer CAST and division, without SQLite 3.46+ %V. SQL Server target uses DATEPART(ISO_WEEK, CAST(value AS DATE)), independent of DATEFIRST for date-valued operands. Oracle target uses TO_NUMBER(TO_CHAR(CAST(value AS DATE), 'IW')) for date-valued operands. Session-dependent SQL Server DATEPART(WEEK/WK/WW), unproven WEEK source functions and other source EXTRACT(WEEK) spellings remain rejected.
- `temporal.date_part.iso_weekday` (Supported) PostgreSQL ISODOW counts Monday=1 through Sunday=7. MySQL WEEKDAY is Monday=0 and lowers with +1; SQLite STRFTIME('%w') is Sunday=0 and lowers with integer modulo +1; Firebird WEEKDAY is Sunday=0 and lowers with MOD(WEEKDAY+6,7)+1 as SMALLINT. SQL Server derives Monday-one numbering from DATEDIFF against 1900-01-01 using normalized modulo, independent of DATEFIRST. Oracle derives Monday-one numbering from Gregorian TRUNC and normalized MOD against DATE '1900-01-01'. Non-PostgreSQL ISODOW source syntax remains rejected.
- `temporal.date_part.iso_year` (Supported) PostgreSQL ISOYEAR is the ISO-8601 week-year, which can differ from calendar YEAR near New Year. MySQL uses YEARWEEK(date,3) DIV 100; SQLite derives the year from the week's Thursday with DATE(...,'-3 days','weekday 4') and casts STRFTIME('%Y') to integer without requiring SQLite 3.46. SQL Server 16.0+ with an explicit target profile derives the Thursday via DATEADD(day,3,DATETRUNC(iso_week,CAST(value AS DATE))); date-valued operands preserve ISO year independently of DATEFIRST. Firebird 5.0+ with an explicit target profile derives the Thursday via nonnegative day offsets from Monday 0001-01-01, integer division by seven, and DATEADD. Oracle uses EXTRACT(YEAR FROM (TRUNC(CAST(value AS DATE),'IW') + 3)) for date-valued operands independent of NLS_CALENDAR. These lowerings emit the date operand once. Missing or older SQL Server and Firebird profiles and non-PostgreSQL ISOYEAR source syntax remain rejected.
- `temporal.date_part.postgres_extended` (Supported) PostgreSQL-native EXTRACT includes DOW, DOY, ISODOW, ISOYEAR, WEEK, EPOCH, CENTURY, DECADE, MILLENNIUM, JULIAN, MILLISECONDS, MICROSECONDS, TIMEZONE, TIMEZONE_HOUR, and TIMEZONE_MINUTE. Firebird has separately proven WEEK, DOW, ISODOW, DOY and versioned ISOYEAR mappings; MySQL/SQLite have separate WEEK, ISODOW and ISOYEAR target mappings; this aggregate stays rejected outside PostgreSQL because other extended fields have no proven lowering.
- `temporal.date_part.quarter` (Supported) QUARTER is represented canonically. PostgreSQL emits native EXTRACT; MySQL and SQL Server use native quarter/datepart semantics; SQLite derives it from the numeric month; Firebird derives it from EXTRACT(MONTH) with integer arithmetic and a SMALLINT cast (no Firebird 5 dependency). Oracle uses CEIL(EXTRACT(MONTH FROM CAST(value AS DATE)) / 3) for date-valued operands, independent of NLS_CALENDAR; Oracle source EXTRACT(QUARTER) remains rejected.
- `temporal.date_part.sunday_zero_weekday` (Supported) PostgreSQL DOW and Firebird native WEEKDAY number Sunday=0 through Saturday=6. MySQL DAYOFWEEK is Sunday=1 and lowers with -1; SQLite STRFTIME('%w') is Sunday=0 but needs an INTEGER cast. SQL Server derives Sunday-zero numbering from DATEDIFF against 1900-01-07 using normalized modulo. Oracle derives Sunday-zero numbering from Gregorian TRUNC and normalized MOD against DATE '1900-01-07'. MySQL/Oracle source EXTRACT(DOW ...) remains invalid.
- `temporal.formatted_parse` (Translated) Formatted parse uses declared provider lowering.
- `temporal.offset_timestamp` (Translated) Offset timestamps use the provider declared representation.
- `temporal.standalone_time` (Translated) Standalone TIME follows provider type capability.
- `temporal.typed_literals` (Translated) Structured Core DATE, TIME, and TIMESTAMP values are represented as typed temporal values and bound as provider parameters. Raw typed-literal spelling is source-profiled before AST canonicalization: PostgreSQL accepts DATE, TIME, TIMESTAMP, TIMESTAMP WITH TIME ZONE, and TIMESTAMP WITHOUT TIME ZONE; TIME WITH TIME ZONE remains fail-closed because the Core scalar model has no offset-time representation. MySQL accepts the basic forms (DATE/TIME/TIMESTAMP) but not WITH/WITHOUT TIME ZONE qualifiers; SQLite rejects ANSI typed-literal spelling; Oracle accepts DATE and TIMESTAMP basic spelling but not standalone TIME or the Core TIMESTAMP WITH/WITHOUT TIME ZONE spelling; Firebird accepts basic DATE/TIME/TIMESTAMP spelling, with zone information carried inside the literal value rather than a WITH/WITHOUT TIME ZONE type qualifier; SQL Server rejects ANSI typed-literal spelling and uses string values with CAST/CONVERT instead.
- `transaction.savepoint` (Supported) Static savepoint analysis with provider-specific transaction boundaries. SQL Server uses SAVE TRANSACTION.
- `window.basic` (Translated) OVER with PARTITION BY and ORDER BY is represented structurally.
- `window.exclude` (Supported) SQL capability 'window.exclude' preserves explicit CURRENT ROW/GROUP/TIES/NO OTHERS frame membership natively for PostgreSQL 11+ / SQLite 3.28+. An explicitly older ServerVersion is rejected. Without a profile Core assumes the current-supported-release baseline; Host must attest the actual engine.
- `window.frame` (Translated) ROWS/RANGE frames are represented structurally.
- `window.groups` (Supported) GROUPS counts native ORDER BY peer groups and requires an explicit ORDER BY. Supported for PostgreSQL 11+ and SQLite 3.28+; explicitly older versions are rejected. An omitted profile assumes the Core current-release baseline; Host must attest live runtime.
- `window.null_treatment` (Rejected) SQL capability 'window.null_treatment' is not proven for target provider Postgres.
- `window.null_treatment.first_last` (Rejected) SQL capability 'window.null_treatment' is not proven for target provider Postgres.
- `window.null_treatment.ignore` (Rejected) SQL capability 'window.null_treatment' is not proven for target provider Postgres.
- `window.range_offset` (Supported) Core permits numeric RANGE offsets except on SQL Server. Frame and ordering validation still apply.

## Sqlite

- `aggregate.filtered_count` (Rejected) FILTER COUNT follows native expression.filter target capability and its provider/version proof.
- `aggregate.filtered_distinct_count` (Rejected) FILTER DISTINCT COUNT follows the native expression.filter capability and its explicit provider/version proof.
- `aggregate.string` (Translated) String aggregation lowers to provider-native syntax.
- `aggregate.string.dynamic_separator` (Rejected) Dynamic aggregate separators remain fail-closed.
- `aggregate.string.ordering` (Rejected) SQLite aggregate-local ORDER BY remains fail-closed unless the target capability profile explicitly declares ServerVersion 3.44 or newer.
- `ddl.truncate_table` (Rejected) Destructive same-provider TRUNCATE TABLE requires one qualified table and independent live validation.
- `dml.advanced` (Rejected) Portable column-only DML RETURNING is tracked separately by dml.returning_output, deterministic explicit-target INSERT conflict handling by dml.upsert_merge, and metadata-assured single-row SQL Server MERGE by dml.merge.single_row. general MERGE with multi-row/table/query sources, Oracle MERGE, cross-provider MERGE lowering, MySQL any-unique-key ON DUPLICATE KEY lowering without a sole-enforced-key equivalence proof, and conflict-update predicates/functions/subqueries remain outside the proven contract.
- `dml.basic` (Translated) INSERT VALUES, UPDATE, and DELETE use the structured DML path.
- `dml.conflict_do_nothing_any` (Rejected) Targetless ON CONFLICT DO NOTHING is available only for native PostgreSQL and version-proven SQLite; other providers remain fail-closed.
- `dml.delete.using` (Rejected) Joined DELETE remains fail-closed for this target provider until an equivalent target-row contract is proven.
- `dml.insert_implicit_columns` (Supported) INSERT INTO table VALUES (...) and INSERT INTO table SELECT ... without an explicit target-column list are preserved only for same-provider native compilation. Core validates uniform implicit VALUES row width but does not guess target-table column order or source/target width for implicit INSERT ... SELECT, leaving the native provider to validate its own schema contract. Cross-provider translation and conflict handling without explicit target columns remain fail-closed.
- `dml.insert_select` (Translated) INSERT SELECT is supported for statically-known source width.
- `dml.insert_select.cte_scope` (Translated) Statement-root CTE INSERT SELECT placement is provider-aware.
- `dml.merge.single_row` (Rejected) Canonical MERGE lowering is currently proven only for native SQL Server single-row USING (VALUES ...) statements; this provider remains fail-closed.
- `dml.nested_cte_scope` (Translated) Nested DML CTEs use scope-preserving direct lowering, including output ordinal ordering.
- `dml.returning.expression` (Rejected) SQLite rich RETURNING requires an explicit target capability profile with ServerVersion 3.35 or newer.
- `dml.returning_output` (Rejected) SQLite DML RETURNING remains fail-closed unless the target capability profile explicitly declares ServerVersion 3.35 or newer.
- `dml.target_alias` (Rejected) SQLite UPDATE/DELETE target aliases use explicit AS and require a proven 3.35+ profile. Single-table mutation alias scope is preserved, including native read-only statement CTEs. Cross-provider statement CTEs, RETURNING and joined mutation alias combinations remain fail-closed.
- `dml.update.boolean_assignment` (Translated) Boolean UPDATE assignment follows scalar-boolean capability.
- `dml.update.from` (Rejected) SQLite UPDATE ... FROM remains fail-closed unless the target capability profile explicitly declares ServerVersion 3.33 or newer.
- `dml.update_expression` (Translated) UPDATE SET accepts structured scalar expressions.
- `dml.upsert_merge` (Rejected) SQLite UPSERT remains fail-closed unless the target capability profile explicitly declares ServerVersion 3.24 or newer.
- `expression.arithmetic` (Translated) Arithmetic operators are preserved structurally.
- `expression.boolean_literal_source` (Translated) Structured Core boolean values remain canonical. Raw SQL Server source rejects bare TRUE/FALSE before AST canonicalization because T-SQL bit constants use 0/1 and Core does not reinterpret those bare tokens as identifiers; quoted identifiers and numeric bit predicates remain available.
- `expression.boolean_select` (Supported) Boolean projection follows provider scalar-boolean capability.
- `expression.cast` (Translated) Standard CAST input is parsed into the closed algebraic SqlType model before normalization. Source spelling is retained for same-provider rendering. Cross-provider lowering uses typed semantics. Provider-native types carry explicit source-provider identity and fail closed at TargetCapability when no equivalent target type is proven. Raw PostgreSQL :: cast spelling remains source-dialect gated and is accepted only when the declared source dialect is PostgreSQL.
- `expression.concat` (Supported) The provider-native || operator is emitted.
- `expression.filter` (Rejected) Aggregate FILTER remains fail-closed unless the Sqlite target capability profile explicitly declares ServerVersion 3.30 or newer.
- `expression.interval` (Rejected) PostgreSQL-style INTERVAL 'literal' has no declared target equivalent for this provider. Raw SQL that parses into this Core interval-literal shape is also rejected when the declared source dialect is non-PostgreSQL; provider-native interval forms such as MySQL INTERVAL expr unit require a separate structured translation contract.
- `expression.like_escape` (Translated) Explicit single-character literal LIKE ESCAPE is represented structurally and emitted for all target providers while the pattern remains parameterized. Dynamic, empty, multi-character, and control-character escape specifications fail-closed. MySQL NO_BACKSLASH_ESCAPES source requires the explicit escape contract for raw LIKE; target rendering does not rely on provider-default escape semantics.
- `expression.modulo` (Supported) Native modulo operator is supported.
- `expression.unary_numeric` (Translated) Unary numeric +expr and -expr are represented structurally for non-literal operands across all providers; signed numeric literals preserve their existing literal representation. Unary plus is normalized as an identity operation and unary minus is emitted natively.
- `function.abbrev` (Rejected) SQL capability 'function.abbrev' is unavailable for Sqlite.
- `function.abs` (Supported) Core models ABS as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.acos` (Rejected) SQL capability 'function.acos' requires SQLite 3.35+ and SQLITE_ENABLE_MATH_FUNCTIONS=1 in the target profile.
- `function.acosd` (Rejected) SQL capability 'function.acosd' is unavailable for Sqlite.
- `function.acosh` (Rejected) SQL capability 'function.acosh' requires SQLite 3.35+ and SQLITE_ENABLE_MATH_FUNCTIONS=1 in the target profile.
- `function.add_months` (Rejected) SQL capability 'function.add_months' is unavailable for Sqlite.
- `function.adddate` (Rejected) SQL capability 'function.adddate' is unavailable for Sqlite.
- `function.addtime` (Rejected) SQL capability 'function.addtime' is unavailable for Sqlite.
- `function.aes_decrypt` (Rejected) SQL capability 'function.aes_decrypt' is unavailable for Sqlite.
- `function.aes_encrypt` (Rejected) SQL capability 'function.aes_encrypt' is unavailable for Sqlite.
- `function.age` (Rejected) SQL capability 'function.age' is unavailable for Sqlite.
- `function.any_value` (Rejected) SQL capability 'function.any_value' is unavailable for Sqlite.
- `function.approx_count_distinct` (Rejected) SQL capability 'function.approx_count_distinct' is unavailable for Sqlite.
- `function.approx_median` (Rejected) SQL capability 'function.approx_median' is unavailable for Sqlite.
- `function.area` (Rejected) SQL capability 'function.area' is unavailable for Sqlite.
- `function.array_agg` (Rejected) SQL capability 'function.array_agg' is unavailable for Sqlite.
- `function.array_append` (Rejected) SQL capability 'function.array_append' is unavailable for Sqlite.
- `function.array_cat` (Rejected) SQL capability 'function.array_cat' is unavailable for Sqlite.
- `function.array_dims` (Rejected) SQL capability 'function.array_dims' is unavailable for Sqlite.
- `function.array_fill` (Rejected) SQL capability 'function.array_fill' is unavailable for Sqlite.
- `function.array_larger` (Rejected) SQL capability 'function.array_larger' is unavailable for Sqlite.
- `function.array_length` (Rejected) SQL capability 'function.array_length' is unavailable for Sqlite.
- `function.array_lower` (Rejected) SQL capability 'function.array_lower' is unavailable for Sqlite.
- `function.array_ndims` (Rejected) SQL capability 'function.array_ndims' is unavailable for Sqlite.
- `function.array_position` (Rejected) SQL capability 'function.array_position' is unavailable for Sqlite.
- `function.array_positions` (Rejected) SQL capability 'function.array_positions' is unavailable for Sqlite.
- `function.array_prepend` (Rejected) SQL capability 'function.array_prepend' is unavailable for Sqlite.
- `function.array_remove` (Rejected) SQL capability 'function.array_remove' is unavailable for Sqlite.
- `function.array_replace` (Rejected) SQL capability 'function.array_replace' is unavailable for Sqlite.
- `function.array_sample` (Rejected) SQL capability 'function.array_sample' is unavailable for Sqlite.
- `function.array_shuffle` (Rejected) SQL capability 'function.array_shuffle' is unavailable for Sqlite.
- `function.array_smaller` (Rejected) SQL capability 'function.array_smaller' is unavailable for Sqlite.
- `function.array_to_json` (Rejected) SQL capability 'function.array_to_json' is unavailable for Sqlite.
- `function.array_to_string` (Rejected) SQL capability 'function.array_to_string' is unavailable for Sqlite.
- `function.array_to_tsvector` (Rejected) SQL capability 'function.array_to_tsvector' is unavailable for Sqlite.
- `function.array_upper` (Rejected) SQL capability 'function.array_upper' is unavailable for Sqlite.
- `function.ascii` (Rejected) SQL capability 'function.ascii' is unavailable for Sqlite.
- `function.ascii_char` (Rejected) SQL capability 'function.ascii_char' is unavailable for Sqlite.
- `function.ascii_val` (Rejected) SQL capability 'function.ascii_val' is unavailable for Sqlite.
- `function.asciistr` (Rejected) SQL capability 'function.asciistr' is unavailable for Sqlite.
- `function.asin` (Rejected) SQL capability 'function.asin' requires SQLite 3.35+ and SQLITE_ENABLE_MATH_FUNCTIONS=1 in the target profile.
- `function.asind` (Rejected) SQL capability 'function.asind' is unavailable for Sqlite.
- `function.asinh` (Rejected) SQL capability 'function.asinh' requires SQLite 3.35+ and SQLITE_ENABLE_MATH_FUNCTIONS=1 in the target profile.
- `function.atan` (Rejected) SQL capability 'function.atan' requires SQLite 3.35+ and SQLITE_ENABLE_MATH_FUNCTIONS=1 in the target profile.
- `function.atan2` (Rejected) SQL capability 'function.atan2' requires SQLite 3.35+ and SQLITE_ENABLE_MATH_FUNCTIONS=1 in the target profile.
- `function.atan2d` (Rejected) SQL capability 'function.atan2d' is unavailable for Sqlite.
- `function.atand` (Rejected) SQL capability 'function.atand' is unavailable for Sqlite.
- `function.atanh` (Rejected) SQL capability 'function.atanh' requires SQLite 3.35+ and SQLITE_ENABLE_MATH_FUNCTIONS=1 in the target profile.
- `function.atn2` (Rejected) SQL capability 'function.atn2' is unavailable for Sqlite.
- `function.avg` (Supported) Core models AVG as a Aggregate function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.base64_decode` (Rejected) SQL capability 'function.base64_decode' is unavailable for Sqlite.
- `function.base64_encode` (Rejected) SQL capability 'function.base64_encode' is unavailable for Sqlite.
- `function.bin` (Rejected) SQL capability 'function.bin' is unavailable for Sqlite.
- `function.bin_and` (Rejected) SQL capability 'function.bin_and' is unavailable for Sqlite.
- `function.bin_not` (Rejected) SQL capability 'function.bin_not' is unavailable for Sqlite.
- `function.bin_or` (Rejected) SQL capability 'function.bin_or' is unavailable for Sqlite.
- `function.bin_shl` (Rejected) SQL capability 'function.bin_shl' is unavailable for Sqlite.
- `function.bin_shl_rot` (Rejected) SQL capability 'function.bin_shl_rot' is unavailable for Sqlite.
- `function.bin_shr` (Rejected) SQL capability 'function.bin_shr' is unavailable for Sqlite.
- `function.bin_shr_rot` (Rejected) SQL capability 'function.bin_shr_rot' is unavailable for Sqlite.
- `function.bin_to_num` (Rejected) SQL capability 'function.bin_to_num' is unavailable for Sqlite.
- `function.bin_to_uuid` (Rejected) SQL capability 'function.bin_to_uuid' is unavailable for Sqlite.
- `function.bin_xor` (Rejected) SQL capability 'function.bin_xor' is unavailable for Sqlite.
- `function.bit` (Rejected) SQL capability 'function.bit' is unavailable for Sqlite.
- `function.bit_and` (Rejected) SQL capability 'function.bit_and' is unavailable for Sqlite.
- `function.bit_and_agg` (Rejected) SQL capability 'function.bit_and_agg' is unavailable for Sqlite.
- `function.bit_count` (Rejected) SQL capability 'function.bit_count' is unavailable for Sqlite.
- `function.bit_length` (Rejected) SQL capability 'function.bit_length' is unavailable for Sqlite.
- `function.bit_or` (Rejected) SQL capability 'function.bit_or' is unavailable for Sqlite.
- `function.bit_or_agg` (Rejected) SQL capability 'function.bit_or_agg' is unavailable for Sqlite.
- `function.bit_xor` (Rejected) SQL capability 'function.bit_xor' is unavailable for Sqlite.
- `function.bit_xor_agg` (Rejected) SQL capability 'function.bit_xor_agg' is unavailable for Sqlite.
- `function.bitand` (Rejected) SQL capability 'function.bitand' is unavailable for Sqlite.
- `function.bitmap_bit_position` (Rejected) SQL capability 'function.bitmap_bit_position' is unavailable for Sqlite.
- `function.bitmap_bucket_number` (Rejected) SQL capability 'function.bitmap_bucket_number' is unavailable for Sqlite.
- `function.bitor` (Rejected) SQL capability 'function.bitor' is unavailable for Sqlite.
- `function.bitxor` (Rejected) SQL capability 'function.bitxor' is unavailable for Sqlite.
- `function.blob_append` (Rejected) SQL capability 'function.blob_append' is unavailable for Sqlite.
- `function.bool` (Rejected) SQL capability 'function.bool' is unavailable for Sqlite.
- `function.bool_and` (Rejected) SQL capability 'function.bool_and' is unavailable for Sqlite.
- `function.bool_or` (Rejected) SQL capability 'function.bool_or' is unavailable for Sqlite.
- `function.bound_box` (Rejected) SQL capability 'function.bound_box' is unavailable for Sqlite.
- `function.box` (Rejected) SQL capability 'function.box' is unavailable for Sqlite.
- `function.bpchar_larger` (Rejected) SQL capability 'function.bpchar_larger' is unavailable for Sqlite.
- `function.bpchar_smaller` (Rejected) SQL capability 'function.bpchar_smaller' is unavailable for Sqlite.
- `function.broadcast` (Rejected) SQL capability 'function.broadcast' is unavailable for Sqlite.
- `function.btrim` (Rejected) SQL capability 'function.btrim' is unavailable for Sqlite.
- `function.cardinality` (Rejected) SQL capability 'function.cardinality' is unavailable for Sqlite.
- `function.cashlarger` (Rejected) SQL capability 'function.cashlarger' is unavailable for Sqlite.
- `function.cashsmaller` (Rejected) SQL capability 'function.cashsmaller' is unavailable for Sqlite.
- `function.cbrt` (Rejected) SQL capability 'function.cbrt' is unavailable for Sqlite.
- `function.center` (Rejected) SQL capability 'function.center' is unavailable for Sqlite.
- `function.changes` (Supported) Native-only CHANGES accepts 0 argument(s). Types and semantics follow the server.
- `function.char` (Supported) Native-only CHAR accepts 1 to 127 argument(s). Types and semantics follow the server.
- `function.char_to_uuid` (Rejected) SQL capability 'function.char_to_uuid' is unavailable for Sqlite.
- `function.chartorowid` (Rejected) SQL capability 'function.chartorowid' is unavailable for Sqlite.
- `function.chr` (Rejected) SQL capability 'function.chr' is unavailable for Sqlite.
- `function.cidr` (Rejected) SQL capability 'function.cidr' is unavailable for Sqlite.
- `function.circle` (Rejected) SQL capability 'function.circle' is unavailable for Sqlite.
- `function.clock_timestamp` (Rejected) SQL capability 'function.clock_timestamp' is unavailable for Sqlite.
- `function.coalesce` (Supported) Core models COALESCE with at least two arguments. Type coercion follows the target.
- `function.coercibility` (Rejected) SQL capability 'function.coercibility' is unavailable for Sqlite.
- `function.col_description` (Rejected) SQL capability 'function.col_description' is unavailable for Sqlite.
- `function.collation` (Rejected) SQL capability 'function.collation' is unavailable for Sqlite.
- `function.compare_decfloat` (Rejected) SQL capability 'function.compare_decfloat' is unavailable for Sqlite.
- `function.compose` (Rejected) SQL capability 'function.compose' is unavailable for Sqlite.
- `function.compress` (Rejected) SQL capability 'function.compress' is unavailable for Sqlite.
- `function.con_dbid_to_id` (Rejected) SQL capability 'function.con_dbid_to_id' is unavailable for Sqlite.
- `function.con_guid_to_id` (Rejected) SQL capability 'function.con_guid_to_id' is unavailable for Sqlite.
- `function.con_id_to_con_name` (Rejected) SQL capability 'function.con_id_to_con_name' is unavailable for Sqlite.
- `function.con_id_to_dbid` (Rejected) SQL capability 'function.con_id_to_dbid' is unavailable for Sqlite.
- `function.con_id_to_guid` (Rejected) SQL capability 'function.con_id_to_guid' is unavailable for Sqlite.
- `function.con_id_to_uid` (Rejected) SQL capability 'function.con_id_to_uid' is unavailable for Sqlite.
- `function.con_name_to_id` (Rejected) SQL capability 'function.con_name_to_id' is unavailable for Sqlite.
- `function.con_uid_to_id` (Rejected) SQL capability 'function.con_uid_to_id' is unavailable for Sqlite.
- `function.concat` (Rejected) SQL capability 'function.concat' requires SQLite 3.44+.
- `function.concat_ws` (Rejected) SQL capability 'function.concat_ws' requires SQLite 3.44+.
- `function.connection_id` (Rejected) SQL capability 'function.connection_id' is unavailable for Sqlite.
- `function.conv` (Rejected) SQL capability 'function.conv' is unavailable for Sqlite.
- `function.convert` (Rejected) SQL capability 'function.convert' is unavailable for Sqlite.
- `function.convert_from` (Rejected) SQL capability 'function.convert_from' is unavailable for Sqlite.
- `function.convert_to` (Rejected) SQL capability 'function.convert_to' is unavailable for Sqlite.
- `function.convert_tz` (Rejected) SQL capability 'function.convert_tz' is unavailable for Sqlite.
- `function.corr` (Rejected) SQL capability 'function.corr' is unavailable for Sqlite.
- `function.cos` (Rejected) SQL capability 'function.cos' requires SQLite 3.35+ and SQLITE_ENABLE_MATH_FUNCTIONS=1 in the target profile.
- `function.cosd` (Rejected) SQL capability 'function.cosd' is unavailable for Sqlite.
- `function.cosh` (Rejected) SQL capability 'function.cosh' requires SQLite 3.35+ and SQLITE_ENABLE_MATH_FUNCTIONS=1 in the target profile.
- `function.cosine_distance` (Rejected) SQL capability 'function.cosine_distance' is unavailable for Sqlite.
- `function.cot` (Rejected) SQL capability 'function.cot' is unavailable for Sqlite.
- `function.cotd` (Rejected) SQL capability 'function.cotd' is unavailable for Sqlite.
- `function.count` (Supported) Core models COUNT as a Aggregate function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.covar_pop` (Rejected) SQL capability 'function.covar_pop' is unavailable for Sqlite.
- `function.covar_samp` (Rejected) SQL capability 'function.covar_samp' is unavailable for Sqlite.
- `function.crc32` (Rejected) SQL capability 'function.crc32' is unavailable for Sqlite.
- `function.crypt_hash` (Rejected) SQL capability 'function.crypt_hash' is unavailable for Sqlite.
- `function.cume_dist` (Supported) Core models CUME_DIST as a Window function with 0 to 0 arguments. Argument, window and provider restrictions still apply.
- `function.curdate` (Rejected) SQL capability 'function.curdate' is unavailable for Sqlite.
- `function.current_database` (Rejected) SQL capability 'function.current_database' is unavailable for Sqlite.
- `function.current_role` (Rejected) SQL capability 'function.current_role' is unavailable for Sqlite.
- `function.current_schema` (Rejected) SQL capability 'function.current_schema' is unavailable for Sqlite.
- `function.current_schemas` (Rejected) SQL capability 'function.current_schemas' is unavailable for Sqlite.
- `function.curtime` (Rejected) SQL capability 'function.curtime' is unavailable for Sqlite.
- `function.datalength` (Rejected) SQL capability 'function.datalength' is unavailable for Sqlite.
- `function.date_add` (Rejected) SQL capability 'function.date_add' is unavailable for Sqlite.
- `function.date_bin` (Rejected) SQL capability 'function.date_bin' is unavailable for Sqlite.
- `function.date_larger` (Rejected) SQL capability 'function.date_larger' is unavailable for Sqlite.
- `function.date_smaller` (Rejected) SQL capability 'function.date_smaller' is unavailable for Sqlite.
- `function.date_subtract` (Rejected) SQL capability 'function.date_subtract' is unavailable for Sqlite.
- `function.date_trunc` (Rejected) SQL capability 'function.date_trunc' is unavailable for Sqlite.
- `function.datemultirange` (Rejected) SQL capability 'function.datemultirange' is unavailable for Sqlite.
- `function.daterange` (Rejected) SQL capability 'function.daterange' is unavailable for Sqlite.
- `function.daterange_canonical` (Rejected) SQL capability 'function.daterange_canonical' is unavailable for Sqlite.
- `function.daterange_subdiff` (Rejected) SQL capability 'function.daterange_subdiff' is unavailable for Sqlite.
- `function.datetime` (Supported) Native-only DATETIME accepts 1 to 127 argument(s). Types and semantics follow the server.
- `function.dayname` (Rejected) SQL capability 'function.dayname' is unavailable for Sqlite.
- `function.dayofmonth` (Rejected) SQL capability 'function.dayofmonth' is unavailable for Sqlite.
- `function.dayofweek` (Rejected) SQL capability 'function.dayofweek' is unavailable for Sqlite.
- `function.dayofyear` (Rejected) SQL capability 'function.dayofyear' is unavailable for Sqlite.
- `function.decode` (Rejected) SQL capability 'function.decode' is unavailable for Sqlite.
- `function.decompose` (Rejected) SQL capability 'function.decompose' is unavailable for Sqlite.
- `function.degrees` (Rejected) SQL capability 'function.degrees' requires SQLite 3.35+ and SQLITE_ENABLE_MATH_FUNCTIONS=1 in the target profile.
- `function.dense_rank` (Supported) Core models DENSE_RANK as a Window function with 0 to 0 arguments. Argument, window and provider restrictions still apply.
- `function.dexp` (Rejected) SQL capability 'function.dexp' is unavailable for Sqlite.
- `function.diagonal` (Rejected) SQL capability 'function.diagonal' is unavailable for Sqlite.
- `function.diameter` (Rejected) SQL capability 'function.diameter' is unavailable for Sqlite.
- `function.difference` (Rejected) SQL capability 'function.difference' is unavailable for Sqlite.
- `function.div` (Rejected) SQL capability 'function.div' is unavailable for Sqlite.
- `function.dlog1` (Rejected) SQL capability 'function.dlog1' is unavailable for Sqlite.
- `function.dlog10` (Rejected) SQL capability 'function.dlog10' is unavailable for Sqlite.
- `function.dround` (Rejected) SQL capability 'function.dround' is unavailable for Sqlite.
- `function.dtrunc` (Rejected) SQL capability 'function.dtrunc' is unavailable for Sqlite.
- `function.dump` (Rejected) SQL capability 'function.dump' is unavailable for Sqlite.
- `function.elt` (Rejected) SQL capability 'function.elt' is unavailable for Sqlite.
- `function.empty_blob` (Rejected) SQL capability 'function.empty_blob' is unavailable for Sqlite.
- `function.empty_clob` (Rejected) SQL capability 'function.empty_clob' is unavailable for Sqlite.
- `function.encode` (Rejected) SQL capability 'function.encode' is unavailable for Sqlite.
- `function.erf` (Rejected) SQL capability 'function.erf' is unavailable for Sqlite.
- `function.erfc` (Rejected) SQL capability 'function.erfc' is unavailable for Sqlite.
- `function.every` (Rejected) SQL capability 'function.every' is unavailable for Sqlite.
- `function.exp` (Rejected) SQL capability 'function.exp' requires SQLite 3.35+ and SQLITE_ENABLE_MATH_FUNCTIONS=1 in the target profile.
- `function.export_set` (Rejected) SQL capability 'function.export_set' is unavailable for Sqlite.
- `function.extractvalue` (Rejected) SQL capability 'function.extractvalue' is unavailable for Sqlite.
- `function.factorial` (Rejected) SQL capability 'function.factorial' is unavailable for Sqlite.
- `function.family` (Rejected) SQL capability 'function.family' is unavailable for Sqlite.
- `function.field` (Rejected) SQL capability 'function.field' is unavailable for Sqlite.
- `function.find_in_set` (Rejected) SQL capability 'function.find_in_set' is unavailable for Sqlite.
- `function.first_day` (Rejected) SQL capability 'function.first_day' is unavailable for Sqlite.
- `function.first_value` (Supported) Core models FIRST_VALUE as a Window function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.float4` (Rejected) SQL capability 'function.float4' is unavailable for Sqlite.
- `function.float4larger` (Rejected) SQL capability 'function.float4larger' is unavailable for Sqlite.
- `function.float4smaller` (Rejected) SQL capability 'function.float4smaller' is unavailable for Sqlite.
- `function.float8` (Rejected) SQL capability 'function.float8' is unavailable for Sqlite.
- `function.float8larger` (Rejected) SQL capability 'function.float8larger' is unavailable for Sqlite.
- `function.float8smaller` (Rejected) SQL capability 'function.float8smaller' is unavailable for Sqlite.
- `function.floor` (Rejected) SQL capability 'function.floor' requires SQLite 3.35+ and SQLITE_ENABLE_MATH_FUNCTIONS=1 in the target profile.
- `function.format` (Rejected) Requires SQLite 3.38+.
- `function.format_bytes` (Rejected) SQL capability 'function.format_bytes' is unavailable for Sqlite.
- `function.format_pico_time` (Rejected) SQL capability 'function.format_pico_time' is unavailable for Sqlite.
- `function.format_type` (Rejected) SQL capability 'function.format_type' is unavailable for Sqlite.
- `function.found_rows` (Rejected) SQL capability 'function.found_rows' is unavailable for Sqlite.
- `function.from_base64` (Rejected) SQL capability 'function.from_base64' is unavailable for Sqlite.
- `function.from_days` (Rejected) SQL capability 'function.from_days' is unavailable for Sqlite.
- `function.from_tz` (Rejected) SQL capability 'function.from_tz' is unavailable for Sqlite.
- `function.from_unixtime` (Rejected) SQL capability 'function.from_unixtime' is unavailable for Sqlite.
- `function.gcd` (Rejected) SQL capability 'function.gcd' is unavailable for Sqlite.
- `function.gen_random_uuid` (Rejected) SQL capability 'function.gen_random_uuid' is unavailable for Sqlite.
- `function.gen_uuid` (Rejected) SQL capability 'function.gen_uuid' is unavailable for Sqlite.
- `function.get_bit` (Rejected) SQL capability 'function.get_bit' is unavailable for Sqlite.
- `function.get_byte` (Rejected) SQL capability 'function.get_byte' is unavailable for Sqlite.
- `function.get_current_ts_config` (Rejected) SQL capability 'function.get_current_ts_config' is unavailable for Sqlite.
- `function.getdatabaseencoding` (Rejected) SQL capability 'function.getdatabaseencoding' is unavailable for Sqlite.
- `function.glob` (Supported) Native-only GLOB accepts 2 argument(s). Types and semantics follow the server.
- `function.greatest` (Rejected) SQL capability 'function.greatest' is unavailable for Sqlite.
- `function.group_id` (Rejected) SQL capability 'function.group_id' is unavailable for Sqlite.
- `function.grouping` (Rejected) SQL capability 'function.grouping' is unavailable for Sqlite.
- `function.grouping_id` (Rejected) SQL capability 'function.grouping_id' is unavailable for Sqlite.
- `function.gtid_subset` (Rejected) SQL capability 'function.gtid_subset' is unavailable for Sqlite.
- `function.gtid_subtract` (Rejected) SQL capability 'function.gtid_subtract' is unavailable for Sqlite.
- `function.has_any_column_privilege` (Rejected) SQL capability 'function.has_any_column_privilege' is unavailable for Sqlite.
- `function.has_column_privilege` (Rejected) SQL capability 'function.has_column_privilege' is unavailable for Sqlite.
- `function.has_database_privilege` (Rejected) SQL capability 'function.has_database_privilege' is unavailable for Sqlite.
- `function.has_foreign_data_wrapper_privilege` (Rejected) SQL capability 'function.has_foreign_data_wrapper_privilege' is unavailable for Sqlite.
- `function.has_function_privilege` (Rejected) SQL capability 'function.has_function_privilege' is unavailable for Sqlite.
- `function.has_language_privilege` (Rejected) SQL capability 'function.has_language_privilege' is unavailable for Sqlite.
- `function.has_parameter_privilege` (Rejected) SQL capability 'function.has_parameter_privilege' is unavailable for Sqlite.
- `function.has_schema_privilege` (Rejected) SQL capability 'function.has_schema_privilege' is unavailable for Sqlite.
- `function.has_sequence_privilege` (Rejected) SQL capability 'function.has_sequence_privilege' is unavailable for Sqlite.
- `function.has_server_privilege` (Rejected) SQL capability 'function.has_server_privilege' is unavailable for Sqlite.
- `function.has_table_privilege` (Rejected) SQL capability 'function.has_table_privilege' is unavailable for Sqlite.
- `function.has_tablespace_privilege` (Rejected) SQL capability 'function.has_tablespace_privilege' is unavailable for Sqlite.
- `function.has_type_privilege` (Rejected) SQL capability 'function.has_type_privilege' is unavailable for Sqlite.
- `function.hash` (Rejected) SQL capability 'function.hash' is unavailable for Sqlite.
- `function.height` (Rejected) SQL capability 'function.height' is unavailable for Sqlite.
- `function.hex` (Supported) Native-only HEX accepts 1 argument(s). Types and semantics follow the server.
- `function.hex_decode` (Rejected) SQL capability 'function.hex_decode' is unavailable for Sqlite.
- `function.hex_encode` (Rejected) SQL capability 'function.hex_encode' is unavailable for Sqlite.
- `function.hextoraw` (Rejected) SQL capability 'function.hextoraw' is unavailable for Sqlite.
- `function.host` (Rejected) SQL capability 'function.host' is unavailable for Sqlite.
- `function.hostmask` (Rejected) SQL capability 'function.hostmask' is unavailable for Sqlite.
- `function.icu_version` (Rejected) SQL capability 'function.icu_version' is unavailable for Sqlite.
- `function.if` (Rejected) SQL capability 'function.if' requires SQLite 3.48+.
- `function.iif` (Rejected) SQL capability 'function.iif' requires SQLite 3.32+.
- `function.inet6_aton` (Rejected) SQL capability 'function.inet6_aton' is unavailable for Sqlite.
- `function.inet6_ntoa` (Rejected) SQL capability 'function.inet6_ntoa' is unavailable for Sqlite.
- `function.inet_aton` (Rejected) SQL capability 'function.inet_aton' is unavailable for Sqlite.
- `function.inet_merge` (Rejected) SQL capability 'function.inet_merge' is unavailable for Sqlite.
- `function.inet_ntoa` (Rejected) SQL capability 'function.inet_ntoa' is unavailable for Sqlite.
- `function.inet_same_family` (Rejected) SQL capability 'function.inet_same_family' is unavailable for Sqlite.
- `function.initcap` (Rejected) SQL capability 'function.initcap' is unavailable for Sqlite.
- `function.inner_product` (Rejected) SQL capability 'function.inner_product' is unavailable for Sqlite.
- `function.instr2` (Rejected) SQL capability 'function.instr2' is unavailable for Sqlite.
- `function.instr4` (Rejected) SQL capability 'function.instr4' is unavailable for Sqlite.
- `function.instrb` (Rejected) SQL capability 'function.instrb' is unavailable for Sqlite.
- `function.instrc` (Rejected) SQL capability 'function.instrc' is unavailable for Sqlite.
- `function.int2` (Rejected) SQL capability 'function.int2' is unavailable for Sqlite.
- `function.int2larger` (Rejected) SQL capability 'function.int2larger' is unavailable for Sqlite.
- `function.int2smaller` (Rejected) SQL capability 'function.int2smaller' is unavailable for Sqlite.
- `function.int4` (Rejected) SQL capability 'function.int4' is unavailable for Sqlite.
- `function.int4inc` (Rejected) SQL capability 'function.int4inc' is unavailable for Sqlite.
- `function.int4larger` (Rejected) SQL capability 'function.int4larger' is unavailable for Sqlite.
- `function.int4multirange` (Rejected) SQL capability 'function.int4multirange' is unavailable for Sqlite.
- `function.int4range` (Rejected) SQL capability 'function.int4range' is unavailable for Sqlite.
- `function.int4range_canonical` (Rejected) SQL capability 'function.int4range_canonical' is unavailable for Sqlite.
- `function.int4range_subdiff` (Rejected) SQL capability 'function.int4range_subdiff' is unavailable for Sqlite.
- `function.int4smaller` (Rejected) SQL capability 'function.int4smaller' is unavailable for Sqlite.
- `function.int8` (Rejected) SQL capability 'function.int8' is unavailable for Sqlite.
- `function.int8dec` (Rejected) SQL capability 'function.int8dec' is unavailable for Sqlite.
- `function.int8inc` (Rejected) SQL capability 'function.int8inc' is unavailable for Sqlite.
- `function.int8larger` (Rejected) SQL capability 'function.int8larger' is unavailable for Sqlite.
- `function.int8multirange` (Rejected) SQL capability 'function.int8multirange' is unavailable for Sqlite.
- `function.int8range` (Rejected) SQL capability 'function.int8range' is unavailable for Sqlite.
- `function.int8range_canonical` (Rejected) SQL capability 'function.int8range_canonical' is unavailable for Sqlite.
- `function.int8range_subdiff` (Rejected) SQL capability 'function.int8range_subdiff' is unavailable for Sqlite.
- `function.int8smaller` (Rejected) SQL capability 'function.int8smaller' is unavailable for Sqlite.
- `function.interval` (Rejected) SQL capability 'function.interval' is unavailable for Sqlite.
- `function.interval_larger` (Rejected) SQL capability 'function.interval_larger' is unavailable for Sqlite.
- `function.interval_smaller` (Rejected) SQL capability 'function.interval_smaller' is unavailable for Sqlite.
- `function.is_free_lock` (Rejected) SQL capability 'function.is_free_lock' is unavailable for Sqlite.
- `function.is_ipv4` (Rejected) SQL capability 'function.is_ipv4' is unavailable for Sqlite.
- `function.is_ipv4_compat` (Rejected) SQL capability 'function.is_ipv4_compat' is unavailable for Sqlite.
- `function.is_ipv4_mapped` (Rejected) SQL capability 'function.is_ipv4_mapped' is unavailable for Sqlite.
- `function.is_ipv6` (Rejected) SQL capability 'function.is_ipv6' is unavailable for Sqlite.
- `function.is_normalized` (Rejected) SQL capability 'function.is_normalized' is unavailable for Sqlite.
- `function.is_used_lock` (Rejected) SQL capability 'function.is_used_lock' is unavailable for Sqlite.
- `function.is_uuid` (Rejected) SQL capability 'function.is_uuid' is unavailable for Sqlite.
- `function.isclosed` (Rejected) SQL capability 'function.isclosed' is unavailable for Sqlite.
- `function.isdate` (Rejected) SQL capability 'function.isdate' is unavailable for Sqlite.
- `function.isempty` (Rejected) SQL capability 'function.isempty' is unavailable for Sqlite.
- `function.isfinite` (Rejected) SQL capability 'function.isfinite' is unavailable for Sqlite.
- `function.ishorizontal` (Rejected) SQL capability 'function.ishorizontal' is unavailable for Sqlite.
- `function.isjson` (Rejected) SQL capability 'function.isjson' is unavailable for Sqlite.
- `function.isnull` (Rejected) SQL capability 'function.isnull' is unavailable for Sqlite.
- `function.isnumeric` (Rejected) SQL capability 'function.isnumeric' is unavailable for Sqlite.
- `function.isopen` (Rejected) SQL capability 'function.isopen' is unavailable for Sqlite.
- `function.isparallel` (Rejected) SQL capability 'function.isparallel' is unavailable for Sqlite.
- `function.isperp` (Rejected) SQL capability 'function.isperp' is unavailable for Sqlite.
- `function.isvertical` (Rejected) SQL capability 'function.isvertical' is unavailable for Sqlite.
- `function.json` (Rejected) SQL capability 'function.json' requires SQLite 3.38+.
- `function.json_agg` (Rejected) SQL capability 'function.json_agg' is unavailable for Sqlite.
- `function.json_agg_strict` (Rejected) SQL capability 'function.json_agg_strict' is unavailable for Sqlite.
- `function.json_array` (Rejected) SQL capability 'function.json_array' requires SQLite 3.38+.
- `function.json_array_append` (Rejected) SQL capability 'function.json_array_append' is unavailable for Sqlite.
- `function.json_array_insert` (Rejected) SQL capability 'function.json_array_insert' is unavailable for Sqlite.
- `function.json_array_length` (Rejected) SQL capability 'function.json_array_length' requires SQLite 3.38+.
- `function.json_arrayagg` (Rejected) SQL capability 'function.json_arrayagg' is unavailable for Sqlite.
- `function.json_build_array` (Rejected) SQL capability 'function.json_build_array' is unavailable for Sqlite.
- `function.json_build_object` (Rejected) SQL capability 'function.json_build_object' is unavailable for Sqlite.
- `function.json_contains` (Rejected) SQL capability 'function.json_contains' is unavailable for Sqlite.
- `function.json_contains_path` (Rejected) SQL capability 'function.json_contains_path' is unavailable for Sqlite.
- `function.json_depth` (Rejected) SQL capability 'function.json_depth' is unavailable for Sqlite.
- `function.json_equal` (Rejected) SQL capability 'function.json_equal' is unavailable for Sqlite.
- `function.json_error_position` (Rejected) SQL capability 'function.json_error_position' requires SQLite 3.42+.
- `function.json_extract_path` (Rejected) SQL capability 'function.json_extract_path' is unavailable for Sqlite.
- `function.json_extract_path_text` (Rejected) SQL capability 'function.json_extract_path_text' is unavailable for Sqlite.
- `function.json_group_array` (Rejected) SQL capability 'function.json_group_array' requires SQLite 3.38+.
- `function.json_group_object` (Rejected) SQL capability 'function.json_group_object' requires SQLite 3.38+.
- `function.json_insert` (Rejected) SQL capability 'function.json_insert' requires SQLite 3.38+.
- `function.json_keys` (Rejected) SQL capability 'function.json_keys' is unavailable for Sqlite.
- `function.json_length` (Rejected) SQL capability 'function.json_length' is unavailable for Sqlite.
- `function.json_merge` (Rejected) SQL capability 'function.json_merge' is unavailable for Sqlite.
- `function.json_merge_patch` (Rejected) SQL capability 'function.json_merge_patch' is unavailable for Sqlite.
- `function.json_merge_preserve` (Rejected) SQL capability 'function.json_merge_preserve' is unavailable for Sqlite.
- `function.json_mergepatch` (Rejected) SQL capability 'function.json_mergepatch' is unavailable for Sqlite.
- `function.json_modify` (Rejected) SQL capability 'function.json_modify' is unavailable for Sqlite.
- `function.json_object` (Rejected) SQL capability 'function.json_object' requires SQLite 3.38+.
- `function.json_object_agg` (Rejected) SQL capability 'function.json_object_agg' is unavailable for Sqlite.
- `function.json_object_agg_strict` (Rejected) SQL capability 'function.json_object_agg_strict' is unavailable for Sqlite.
- `function.json_object_agg_unique` (Rejected) SQL capability 'function.json_object_agg_unique' is unavailable for Sqlite.
- `function.json_object_agg_unique_strict` (Rejected) SQL capability 'function.json_object_agg_unique_strict' is unavailable for Sqlite.
- `function.json_objectagg` (Rejected) SQL capability 'function.json_objectagg' is unavailable for Sqlite.
- `function.json_overlaps` (Rejected) SQL capability 'function.json_overlaps' is unavailable for Sqlite.
- `function.json_patch` (Rejected) SQL capability 'function.json_patch' requires SQLite 3.38+.
- `function.json_pretty` (Rejected) SQL capability 'function.json_pretty' requires SQLite 3.46+.
- `function.json_query` (Rejected) SQL capability 'function.json_query' is unavailable for Sqlite.
- `function.json_quote` (Rejected) SQL capability 'function.json_quote' requires SQLite 3.38+.
- `function.json_remove` (Rejected) SQL capability 'function.json_remove' requires SQLite 3.38+.
- `function.json_replace` (Rejected) SQL capability 'function.json_replace' requires SQLite 3.38+.
- `function.json_scalar` (Rejected) SQL capability 'function.json_scalar' is unavailable for Sqlite.
- `function.json_schema_valid` (Rejected) SQL capability 'function.json_schema_valid' is unavailable for Sqlite.
- `function.json_schema_validation_report` (Rejected) SQL capability 'function.json_schema_validation_report' is unavailable for Sqlite.
- `function.json_search` (Rejected) SQL capability 'function.json_search' is unavailable for Sqlite.
- `function.json_serialize` (Rejected) SQL capability 'function.json_serialize' is unavailable for Sqlite.
- `function.json_storage_free` (Rejected) SQL capability 'function.json_storage_free' is unavailable for Sqlite.
- `function.json_storage_size` (Rejected) SQL capability 'function.json_storage_size' is unavailable for Sqlite.
- `function.json_strip_nulls` (Rejected) SQL capability 'function.json_strip_nulls' is unavailable for Sqlite.
- `function.json_to_tsvector` (Rejected) SQL capability 'function.json_to_tsvector' is unavailable for Sqlite.
- `function.json_type` (Rejected) SQL capability 'function.json_type' requires SQLite 3.38+.
- `function.json_typeof` (Rejected) SQL capability 'function.json_typeof' is unavailable for Sqlite.
- `function.json_unquote` (Rejected) SQL capability 'function.json_unquote' is unavailable for Sqlite.
- `function.json_valid` (Rejected) SQL capability 'function.json_valid' requires SQLite 3.38+.
- `function.json_value` (Rejected) SQL capability 'function.json_value' is unavailable for Sqlite.
- `function.jsonb` (Rejected) SQL capability 'function.jsonb' requires SQLite 3.45+.
- `function.jsonb_agg` (Rejected) SQL capability 'function.jsonb_agg' is unavailable for Sqlite.
- `function.jsonb_agg_strict` (Rejected) SQL capability 'function.jsonb_agg_strict' is unavailable for Sqlite.
- `function.jsonb_array` (Rejected) SQL capability 'function.jsonb_array' requires SQLite 3.45+.
- `function.jsonb_array_length` (Rejected) SQL capability 'function.jsonb_array_length' is unavailable for Sqlite.
- `function.jsonb_build_array` (Rejected) SQL capability 'function.jsonb_build_array' is unavailable for Sqlite.
- `function.jsonb_build_object` (Rejected) SQL capability 'function.jsonb_build_object' is unavailable for Sqlite.
- `function.jsonb_extract` (Rejected) SQL capability 'function.jsonb_extract' requires SQLite 3.45+.
- `function.jsonb_extract_path` (Rejected) SQL capability 'function.jsonb_extract_path' is unavailable for Sqlite.
- `function.jsonb_extract_path_text` (Rejected) SQL capability 'function.jsonb_extract_path_text' is unavailable for Sqlite.
- `function.jsonb_group_array` (Rejected) SQL capability 'function.jsonb_group_array' requires SQLite 3.45+.
- `function.jsonb_group_object` (Rejected) SQL capability 'function.jsonb_group_object' requires SQLite 3.45+.
- `function.jsonb_insert` (Rejected) SQL capability 'function.jsonb_insert' requires SQLite 3.45+.
- `function.jsonb_object` (Rejected) SQL capability 'function.jsonb_object' requires SQLite 3.45+.
- `function.jsonb_object_agg` (Rejected) SQL capability 'function.jsonb_object_agg' is unavailable for Sqlite.
- `function.jsonb_object_agg_strict` (Rejected) SQL capability 'function.jsonb_object_agg_strict' is unavailable for Sqlite.
- `function.jsonb_object_agg_unique` (Rejected) SQL capability 'function.jsonb_object_agg_unique' is unavailable for Sqlite.
- `function.jsonb_object_agg_unique_strict` (Rejected) SQL capability 'function.jsonb_object_agg_unique_strict' is unavailable for Sqlite.
- `function.jsonb_patch` (Rejected) SQL capability 'function.jsonb_patch' requires SQLite 3.45+.
- `function.jsonb_path_exists` (Rejected) SQL capability 'function.jsonb_path_exists' is unavailable for Sqlite.
- `function.jsonb_path_exists_opr` (Rejected) SQL capability 'function.jsonb_path_exists_opr' is unavailable for Sqlite.
- `function.jsonb_path_exists_tz` (Rejected) SQL capability 'function.jsonb_path_exists_tz' is unavailable for Sqlite.
- `function.jsonb_path_match` (Rejected) SQL capability 'function.jsonb_path_match' is unavailable for Sqlite.
- `function.jsonb_path_match_opr` (Rejected) SQL capability 'function.jsonb_path_match_opr' is unavailable for Sqlite.
- `function.jsonb_path_match_tz` (Rejected) SQL capability 'function.jsonb_path_match_tz' is unavailable for Sqlite.
- `function.jsonb_path_query_array` (Rejected) SQL capability 'function.jsonb_path_query_array' is unavailable for Sqlite.
- `function.jsonb_path_query_array_tz` (Rejected) SQL capability 'function.jsonb_path_query_array_tz' is unavailable for Sqlite.
- `function.jsonb_path_query_first` (Rejected) SQL capability 'function.jsonb_path_query_first' is unavailable for Sqlite.
- `function.jsonb_path_query_first_tz` (Rejected) SQL capability 'function.jsonb_path_query_first_tz' is unavailable for Sqlite.
- `function.jsonb_pretty` (Rejected) SQL capability 'function.jsonb_pretty' is unavailable for Sqlite.
- `function.jsonb_remove` (Rejected) SQL capability 'function.jsonb_remove' requires SQLite 3.45+.
- `function.jsonb_replace` (Rejected) SQL capability 'function.jsonb_replace' requires SQLite 3.45+.
- `function.jsonb_set` (Rejected) SQL capability 'function.jsonb_set' requires SQLite 3.45+.
- `function.jsonb_set_lax` (Rejected) SQL capability 'function.jsonb_set_lax' is unavailable for Sqlite.
- `function.jsonb_strip_nulls` (Rejected) SQL capability 'function.jsonb_strip_nulls' is unavailable for Sqlite.
- `function.jsonb_to_tsvector` (Rejected) SQL capability 'function.jsonb_to_tsvector' is unavailable for Sqlite.
- `function.jsonb_typeof` (Rejected) SQL capability 'function.jsonb_typeof' is unavailable for Sqlite.
- `function.julianday` (Supported) Native-only JULIANDAY accepts 1 to 127 argument(s). Types and semantics follow the server.
- `function.justify_days` (Rejected) SQL capability 'function.justify_days' is unavailable for Sqlite.
- `function.justify_hours` (Rejected) SQL capability 'function.justify_hours' is unavailable for Sqlite.
- `function.justify_interval` (Rejected) SQL capability 'function.justify_interval' is unavailable for Sqlite.
- `function.kurtosis_pop` (Rejected) SQL capability 'function.kurtosis_pop' is unavailable for Sqlite.
- `function.kurtosis_samp` (Rejected) SQL capability 'function.kurtosis_samp' is unavailable for Sqlite.
- `function.l1_distance` (Rejected) SQL capability 'function.l1_distance' is unavailable for Sqlite.
- `function.l2_distance` (Rejected) SQL capability 'function.l2_distance' is unavailable for Sqlite.
- `function.lag` (Supported) Core models LAG as a Window function with 1 to 3 arguments. Argument, window and provider restrictions still apply.
- `function.lag.negative_offset` (Supported) Core permits a negative literal offset for LAG. Server execution is not verified.
- `function.last_day` (Rejected) SQL capability 'function.last_day' is unavailable for Sqlite.
- `function.last_insert_id` (Rejected) SQL capability 'function.last_insert_id' is unavailable for Sqlite.
- `function.last_insert_rowid` (Supported) Native-only LAST_INSERT_ROWID accepts 0 argument(s). Types and semantics follow the server.
- `function.last_value` (Supported) Core models LAST_VALUE as a Window function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.lcase` (Rejected) SQL capability 'function.lcase' is unavailable for Sqlite.
- `function.lcm` (Rejected) SQL capability 'function.lcm' is unavailable for Sqlite.
- `function.lead` (Supported) Core models LEAD as a Window function with 1 to 3 arguments. Argument, window and provider restrictions still apply.
- `function.lead.negative_offset` (Supported) Core permits a negative literal offset for LEAD. Server execution is not verified.
- `function.least` (Rejected) SQL capability 'function.least' is unavailable for Sqlite.
- `function.left` (Rejected) SQL capability 'function.left' is unavailable for Sqlite.
- `function.left_shift` (Rejected) SQL capability 'function.left_shift' is unavailable for Sqlite.
- `function.length2` (Rejected) SQL capability 'function.length2' is unavailable for Sqlite.
- `function.length4` (Rejected) SQL capability 'function.length4' is unavailable for Sqlite.
- `function.lengthb` (Rejected) SQL capability 'function.lengthb' is unavailable for Sqlite.
- `function.lengthc` (Rejected) SQL capability 'function.lengthc' is unavailable for Sqlite.
- `function.like` (Supported) Native-only LIKE accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.like_escape` (Rejected) SQL capability 'function.like_escape' is unavailable for Sqlite.
- `function.likely` (Supported) Native-only LIKELY accepts 1 argument(s). Types and semantics follow the server.
- `function.line` (Rejected) SQL capability 'function.line' is unavailable for Sqlite.
- `function.ln` (Rejected) SQL capability 'function.ln' requires SQLite 3.35+ and SQLITE_ENABLE_MATH_FUNCTIONS=1 in the target profile.
- `function.lnnvl` (Rejected) SQL capability 'function.lnnvl' is unavailable for Sqlite.
- `function.log` (Rejected) SQL capability 'function.log' requires SQLite 3.35+ and SQLITE_ENABLE_MATH_FUNCTIONS=1 in the target profile.
- `function.log10` (Rejected) SQL capability 'function.log10' requires SQLite 3.35+ and SQLITE_ENABLE_MATH_FUNCTIONS=1 in the target profile.
- `function.log2` (Rejected) SQL capability 'function.log2' requires SQLite 3.35+ and SQLITE_ENABLE_MATH_FUNCTIONS=1 in the target profile.
- `function.lower` (Supported) Core models LOWER as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.lower_inc` (Rejected) SQL capability 'function.lower_inc' is unavailable for Sqlite.
- `function.lower_inf` (Rejected) SQL capability 'function.lower_inf' is unavailable for Sqlite.
- `function.lpad` (Rejected) SQL capability 'function.lpad' is unavailable for Sqlite.
- `function.lseg` (Rejected) SQL capability 'function.lseg' is unavailable for Sqlite.
- `function.ltrim` (Supported) Core models LTRIM as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.macaddr` (Rejected) SQL capability 'function.macaddr' is unavailable for Sqlite.
- `function.macaddr8` (Rejected) SQL capability 'function.macaddr8' is unavailable for Sqlite.
- `function.macaddr8_set7bit` (Rejected) SQL capability 'function.macaddr8_set7bit' is unavailable for Sqlite.
- `function.make_date` (Rejected) SQL capability 'function.make_date' is unavailable for Sqlite.
- `function.make_dbkey` (Rejected) SQL capability 'function.make_dbkey' is unavailable for Sqlite.
- `function.make_interval` (Rejected) SQL capability 'function.make_interval' is unavailable for Sqlite.
- `function.make_set` (Rejected) SQL capability 'function.make_set' is unavailable for Sqlite.
- `function.make_time` (Rejected) SQL capability 'function.make_time' is unavailable for Sqlite.
- `function.make_timestamp` (Rejected) SQL capability 'function.make_timestamp' is unavailable for Sqlite.
- `function.make_timestamptz` (Rejected) SQL capability 'function.make_timestamptz' is unavailable for Sqlite.
- `function.makedate` (Rejected) SQL capability 'function.makedate' is unavailable for Sqlite.
- `function.maketime` (Rejected) SQL capability 'function.maketime' is unavailable for Sqlite.
- `function.masklen` (Rejected) SQL capability 'function.masklen' is unavailable for Sqlite.
- `function.max` (Supported) Core models MAX as a Aggregate function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.maxvalue` (Rejected) SQL capability 'function.maxvalue' is unavailable for Sqlite.
- `function.mbrcontains` (Rejected) SQL capability 'function.mbrcontains' is unavailable for Sqlite.
- `function.mbrcoveredby` (Rejected) SQL capability 'function.mbrcoveredby' is unavailable for Sqlite.
- `function.mbrcovers` (Rejected) SQL capability 'function.mbrcovers' is unavailable for Sqlite.
- `function.mbrdisjoint` (Rejected) SQL capability 'function.mbrdisjoint' is unavailable for Sqlite.
- `function.mbrequals` (Rejected) SQL capability 'function.mbrequals' is unavailable for Sqlite.
- `function.mbrintersects` (Rejected) SQL capability 'function.mbrintersects' is unavailable for Sqlite.
- `function.mbroverlaps` (Rejected) SQL capability 'function.mbroverlaps' is unavailable for Sqlite.
- `function.mbrtouches` (Rejected) SQL capability 'function.mbrtouches' is unavailable for Sqlite.
- `function.mbrwithin` (Rejected) SQL capability 'function.mbrwithin' is unavailable for Sqlite.
- `function.md5` (Rejected) SQL capability 'function.md5' is unavailable for Sqlite.
- `function.median` (Rejected) SQL capability 'function.median' is unavailable for Sqlite.
- `function.mid` (Rejected) SQL capability 'function.mid' is unavailable for Sqlite.
- `function.min` (Supported) Core models MIN as a Aggregate function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.min_scale` (Rejected) SQL capability 'function.min_scale' is unavailable for Sqlite.
- `function.minvalue` (Rejected) SQL capability 'function.minvalue' is unavailable for Sqlite.
- `function.mod` (Rejected) SQL capability 'function.mod' requires SQLite 3.35+ and SQLITE_ENABLE_MATH_FUNCTIONS=1 in the target profile.
- `function.money` (Rejected) SQL capability 'function.money' is unavailable for Sqlite.
- `function.monthname` (Rejected) SQL capability 'function.monthname' is unavailable for Sqlite.
- `function.months_between` (Rejected) SQL capability 'function.months_between' is unavailable for Sqlite.
- `function.multirange` (Rejected) SQL capability 'function.multirange' is unavailable for Sqlite.
- `function.name` (Rejected) SQL capability 'function.name' is unavailable for Sqlite.
- `function.name_const` (Rejected) SQL capability 'function.name_const' is unavailable for Sqlite.
- `function.nanvl` (Rejected) SQL capability 'function.nanvl' is unavailable for Sqlite.
- `function.nchar` (Rejected) SQL capability 'function.nchar' is unavailable for Sqlite.
- `function.nchr` (Rejected) SQL capability 'function.nchr' is unavailable for Sqlite.
- `function.netmask` (Rejected) SQL capability 'function.netmask' is unavailable for Sqlite.
- `function.network` (Rejected) SQL capability 'function.network' is unavailable for Sqlite.
- `function.network_larger` (Rejected) SQL capability 'function.network_larger' is unavailable for Sqlite.
- `function.network_smaller` (Rejected) SQL capability 'function.network_smaller' is unavailable for Sqlite.
- `function.new_time` (Rejected) SQL capability 'function.new_time' is unavailable for Sqlite.
- `function.next_day` (Rejected) SQL capability 'function.next_day' is unavailable for Sqlite.
- `function.nls_charset_decl_len` (Rejected) SQL capability 'function.nls_charset_decl_len' is unavailable for Sqlite.
- `function.nls_charset_id` (Rejected) SQL capability 'function.nls_charset_id' is unavailable for Sqlite.
- `function.nls_charset_name` (Rejected) SQL capability 'function.nls_charset_name' is unavailable for Sqlite.
- `function.nls_collation_id` (Rejected) SQL capability 'function.nls_collation_id' is unavailable for Sqlite.
- `function.nls_collation_name` (Rejected) SQL capability 'function.nls_collation_name' is unavailable for Sqlite.
- `function.nls_initcap` (Rejected) SQL capability 'function.nls_initcap' is unavailable for Sqlite.
- `function.nls_lower` (Rejected) SQL capability 'function.nls_lower' is unavailable for Sqlite.
- `function.nls_upper` (Rejected) SQL capability 'function.nls_upper' is unavailable for Sqlite.
- `function.nlssort` (Rejected) SQL capability 'function.nlssort' is unavailable for Sqlite.
- `function.normalize` (Rejected) SQL capability 'function.normalize' is unavailable for Sqlite.
- `function.normalize_decfloat` (Rejected) SQL capability 'function.normalize_decfloat' is unavailable for Sqlite.
- `function.notlike` (Rejected) SQL capability 'function.notlike' is unavailable for Sqlite.
- `function.npoints` (Rejected) SQL capability 'function.npoints' is unavailable for Sqlite.
- `function.nth_value` (Supported) Core models NTH_VALUE as a Window function with 2 to 2 arguments. Argument, window and provider restrictions still apply.
- `function.ntile` (Supported) Core models NTILE as a Window function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.nullif` (Supported) Core models NULLIF as a Scalar function with 2 to 2 arguments. Argument, window and provider restrictions still apply.
- `function.num_nonnulls` (Rejected) SQL capability 'function.num_nonnulls' is unavailable for Sqlite.
- `function.num_nulls` (Rejected) SQL capability 'function.num_nulls' is unavailable for Sqlite.
- `function.numeric` (Rejected) SQL capability 'function.numeric' is unavailable for Sqlite.
- `function.numeric_div_trunc` (Rejected) SQL capability 'function.numeric_div_trunc' is unavailable for Sqlite.
- `function.numeric_exp` (Rejected) SQL capability 'function.numeric_exp' is unavailable for Sqlite.
- `function.numeric_inc` (Rejected) SQL capability 'function.numeric_inc' is unavailable for Sqlite.
- `function.numeric_larger` (Rejected) SQL capability 'function.numeric_larger' is unavailable for Sqlite.
- `function.numeric_ln` (Rejected) SQL capability 'function.numeric_ln' is unavailable for Sqlite.
- `function.numeric_log` (Rejected) SQL capability 'function.numeric_log' is unavailable for Sqlite.
- `function.numeric_smaller` (Rejected) SQL capability 'function.numeric_smaller' is unavailable for Sqlite.
- `function.numeric_sqrt` (Rejected) SQL capability 'function.numeric_sqrt' is unavailable for Sqlite.
- `function.nummultirange` (Rejected) SQL capability 'function.nummultirange' is unavailable for Sqlite.
- `function.numnode` (Rejected) SQL capability 'function.numnode' is unavailable for Sqlite.
- `function.numrange` (Rejected) SQL capability 'function.numrange' is unavailable for Sqlite.
- `function.numrange_subdiff` (Rejected) SQL capability 'function.numrange_subdiff' is unavailable for Sqlite.
- `function.numtodsinterval` (Rejected) SQL capability 'function.numtodsinterval' is unavailable for Sqlite.
- `function.numtoyminterval` (Rejected) SQL capability 'function.numtoyminterval' is unavailable for Sqlite.
- `function.nvl2` (Rejected) SQL capability 'function.nvl2' is unavailable for Sqlite.
- `function.obj_description` (Rejected) SQL capability 'function.obj_description' is unavailable for Sqlite.
- `function.oct` (Rejected) SQL capability 'function.oct' is unavailable for Sqlite.
- `function.octet_length` (Rejected) SQL capability 'function.octet_length' requires SQLite 3.43+.
- `function.oid` (Rejected) SQL capability 'function.oid' is unavailable for Sqlite.
- `function.oidlarger` (Rejected) SQL capability 'function.oidlarger' is unavailable for Sqlite.
- `function.oidsmaller` (Rejected) SQL capability 'function.oidsmaller' is unavailable for Sqlite.
- `function.ora_hash` (Rejected) SQL capability 'function.ora_hash' is unavailable for Sqlite.
- `function.oracle_sysdate` (Rejected) Oracle SYSDATE is native-only because its server-clock DATE semantics are not interchangeable with provider current-timestamp functions.
- `function.ord` (Rejected) SQL capability 'function.ord' is unavailable for Sqlite.
- `function.overlaps` (Rejected) SQL capability 'function.overlaps' is unavailable for Sqlite.
- `function.overlay` (Rejected) SQL capability 'function.overlay' is unavailable for Sqlite.
- `function.parse_ident` (Rejected) SQL capability 'function.parse_ident' is unavailable for Sqlite.
- `function.path` (Rejected) SQL capability 'function.path' is unavailable for Sqlite.
- `function.patindex` (Rejected) SQL capability 'function.patindex' is unavailable for Sqlite.
- `function.pclose` (Rejected) SQL capability 'function.pclose' is unavailable for Sqlite.
- `function.percent_rank` (Supported) Core models PERCENT_RANK as a Window function with 0 to 0 arguments. Argument, window and provider restrictions still apply.
- `function.period_add` (Rejected) SQL capability 'function.period_add' is unavailable for Sqlite.
- `function.period_diff` (Rejected) SQL capability 'function.period_diff' is unavailable for Sqlite.
- `function.pg_backend_pid` (Rejected) SQL capability 'function.pg_backend_pid' is unavailable for Sqlite.
- `function.pg_basetype` (Rejected) SQL capability 'function.pg_basetype' is unavailable for Sqlite.
- `function.pg_blocking_pids` (Rejected) SQL capability 'function.pg_blocking_pids' is unavailable for Sqlite.
- `function.pg_char_to_encoding` (Rejected) SQL capability 'function.pg_char_to_encoding' is unavailable for Sqlite.
- `function.pg_client_encoding` (Rejected) SQL capability 'function.pg_client_encoding' is unavailable for Sqlite.
- `function.pg_collation_actual_version` (Rejected) SQL capability 'function.pg_collation_actual_version' is unavailable for Sqlite.
- `function.pg_collation_for` (Rejected) SQL capability 'function.pg_collation_for' is unavailable for Sqlite.
- `function.pg_collation_is_visible` (Rejected) SQL capability 'function.pg_collation_is_visible' is unavailable for Sqlite.
- `function.pg_column_compression` (Rejected) SQL capability 'function.pg_column_compression' is unavailable for Sqlite.
- `function.pg_column_is_updatable` (Rejected) SQL capability 'function.pg_column_is_updatable' is unavailable for Sqlite.
- `function.pg_column_size` (Rejected) SQL capability 'function.pg_column_size' is unavailable for Sqlite.
- `function.pg_column_toast_chunk_id` (Rejected) SQL capability 'function.pg_column_toast_chunk_id' is unavailable for Sqlite.
- `function.pg_conf_load_time` (Rejected) SQL capability 'function.pg_conf_load_time' is unavailable for Sqlite.
- `function.pg_conversion_is_visible` (Rejected) SQL capability 'function.pg_conversion_is_visible' is unavailable for Sqlite.
- `function.pg_current_snapshot` (Rejected) SQL capability 'function.pg_current_snapshot' is unavailable for Sqlite.
- `function.pg_current_wal_flush_lsn` (Rejected) SQL capability 'function.pg_current_wal_flush_lsn' is unavailable for Sqlite.
- `function.pg_current_wal_insert_lsn` (Rejected) SQL capability 'function.pg_current_wal_insert_lsn' is unavailable for Sqlite.
- `function.pg_current_wal_lsn` (Rejected) SQL capability 'function.pg_current_wal_lsn' is unavailable for Sqlite.
- `function.pg_database_collation_actual_version` (Rejected) SQL capability 'function.pg_database_collation_actual_version' is unavailable for Sqlite.
- `function.pg_database_size` (Rejected) SQL capability 'function.pg_database_size' is unavailable for Sqlite.
- `function.pg_describe_object` (Rejected) SQL capability 'function.pg_describe_object' is unavailable for Sqlite.
- `function.pg_encoding_max_length` (Rejected) SQL capability 'function.pg_encoding_max_length' is unavailable for Sqlite.
- `function.pg_encoding_to_char` (Rejected) SQL capability 'function.pg_encoding_to_char' is unavailable for Sqlite.
- `function.pg_function_is_visible` (Rejected) SQL capability 'function.pg_function_is_visible' is unavailable for Sqlite.
- `function.pg_get_function_arg_default` (Rejected) SQL capability 'function.pg_get_function_arg_default' is unavailable for Sqlite.
- `function.pg_get_function_arguments` (Rejected) SQL capability 'function.pg_get_function_arguments' is unavailable for Sqlite.
- `function.pg_get_function_identity_arguments` (Rejected) SQL capability 'function.pg_get_function_identity_arguments' is unavailable for Sqlite.
- `function.pg_get_function_result` (Rejected) SQL capability 'function.pg_get_function_result' is unavailable for Sqlite.
- `function.pg_get_function_sqlbody` (Rejected) SQL capability 'function.pg_get_function_sqlbody' is unavailable for Sqlite.
- `function.pg_get_functiondef` (Rejected) SQL capability 'function.pg_get_functiondef' is unavailable for Sqlite.
- `function.pg_get_partition_constraintdef` (Rejected) SQL capability 'function.pg_get_partition_constraintdef' is unavailable for Sqlite.
- `function.pg_get_partkeydef` (Rejected) SQL capability 'function.pg_get_partkeydef' is unavailable for Sqlite.
- `function.pg_get_replica_identity_index` (Rejected) SQL capability 'function.pg_get_replica_identity_index' is unavailable for Sqlite.
- `function.pg_get_serial_sequence` (Rejected) SQL capability 'function.pg_get_serial_sequence' is unavailable for Sqlite.
- `function.pg_get_statisticsobjdef` (Rejected) SQL capability 'function.pg_get_statisticsobjdef' is unavailable for Sqlite.
- `function.pg_get_statisticsobjdef_columns` (Rejected) SQL capability 'function.pg_get_statisticsobjdef_columns' is unavailable for Sqlite.
- `function.pg_get_statisticsobjdef_expressions` (Rejected) SQL capability 'function.pg_get_statisticsobjdef_expressions' is unavailable for Sqlite.
- `function.pg_get_userbyid` (Rejected) SQL capability 'function.pg_get_userbyid' is unavailable for Sqlite.
- `function.pg_has_role` (Rejected) SQL capability 'function.pg_has_role' is unavailable for Sqlite.
- `function.pg_index_column_has_property` (Rejected) SQL capability 'function.pg_index_column_has_property' is unavailable for Sqlite.
- `function.pg_index_has_property` (Rejected) SQL capability 'function.pg_index_has_property' is unavailable for Sqlite.
- `function.pg_indexam_has_property` (Rejected) SQL capability 'function.pg_indexam_has_property' is unavailable for Sqlite.
- `function.pg_indexes_size` (Rejected) SQL capability 'function.pg_indexes_size' is unavailable for Sqlite.
- `function.pg_input_error_info` (Rejected) SQL capability 'function.pg_input_error_info' is unavailable for Sqlite.
- `function.pg_input_is_valid` (Rejected) SQL capability 'function.pg_input_is_valid' is unavailable for Sqlite.
- `function.pg_is_in_recovery` (Rejected) SQL capability 'function.pg_is_in_recovery' is unavailable for Sqlite.
- `function.pg_is_other_temp_schema` (Rejected) SQL capability 'function.pg_is_other_temp_schema' is unavailable for Sqlite.
- `function.pg_jit_available` (Rejected) SQL capability 'function.pg_jit_available' is unavailable for Sqlite.
- `function.pg_last_wal_receive_lsn` (Rejected) SQL capability 'function.pg_last_wal_receive_lsn' is unavailable for Sqlite.
- `function.pg_last_wal_replay_lsn` (Rejected) SQL capability 'function.pg_last_wal_replay_lsn' is unavailable for Sqlite.
- `function.pg_last_xact_replay_timestamp` (Rejected) SQL capability 'function.pg_last_xact_replay_timestamp' is unavailable for Sqlite.
- `function.pg_lsn` (Rejected) SQL capability 'function.pg_lsn' is unavailable for Sqlite.
- `function.pg_lsn_larger` (Rejected) SQL capability 'function.pg_lsn_larger' is unavailable for Sqlite.
- `function.pg_lsn_smaller` (Rejected) SQL capability 'function.pg_lsn_smaller' is unavailable for Sqlite.
- `function.pg_my_temp_schema` (Rejected) SQL capability 'function.pg_my_temp_schema' is unavailable for Sqlite.
- `function.pg_notification_queue_usage` (Rejected) SQL capability 'function.pg_notification_queue_usage' is unavailable for Sqlite.
- `function.pg_opclass_is_visible` (Rejected) SQL capability 'function.pg_opclass_is_visible' is unavailable for Sqlite.
- `function.pg_operator_is_visible` (Rejected) SQL capability 'function.pg_operator_is_visible' is unavailable for Sqlite.
- `function.pg_opfamily_is_visible` (Rejected) SQL capability 'function.pg_opfamily_is_visible' is unavailable for Sqlite.
- `function.pg_partition_root` (Rejected) SQL capability 'function.pg_partition_root' is unavailable for Sqlite.
- `function.pg_postmaster_start_time` (Rejected) SQL capability 'function.pg_postmaster_start_time' is unavailable for Sqlite.
- `function.pg_relation_filenode` (Rejected) SQL capability 'function.pg_relation_filenode' is unavailable for Sqlite.
- `function.pg_relation_filepath` (Rejected) SQL capability 'function.pg_relation_filepath' is unavailable for Sqlite.
- `function.pg_relation_is_publishable` (Rejected) SQL capability 'function.pg_relation_is_publishable' is unavailable for Sqlite.
- `function.pg_relation_is_updatable` (Rejected) SQL capability 'function.pg_relation_is_updatable' is unavailable for Sqlite.
- `function.pg_relation_size` (Rejected) SQL capability 'function.pg_relation_size' is unavailable for Sqlite.
- `function.pg_safe_snapshot_blocking_pids` (Rejected) SQL capability 'function.pg_safe_snapshot_blocking_pids' is unavailable for Sqlite.
- `function.pg_settings_get_flags` (Rejected) SQL capability 'function.pg_settings_get_flags' is unavailable for Sqlite.
- `function.pg_size_bytes` (Rejected) SQL capability 'function.pg_size_bytes' is unavailable for Sqlite.
- `function.pg_size_pretty` (Rejected) SQL capability 'function.pg_size_pretty' is unavailable for Sqlite.
- `function.pg_snapshot_xmax` (Rejected) SQL capability 'function.pg_snapshot_xmax' is unavailable for Sqlite.
- `function.pg_snapshot_xmin` (Rejected) SQL capability 'function.pg_snapshot_xmin' is unavailable for Sqlite.
- `function.pg_stat_get_analyze_count` (Rejected) SQL capability 'function.pg_stat_get_analyze_count' is unavailable for Sqlite.
- `function.pg_stat_get_autoanalyze_count` (Rejected) SQL capability 'function.pg_stat_get_autoanalyze_count' is unavailable for Sqlite.
- `function.pg_stat_get_autovacuum_count` (Rejected) SQL capability 'function.pg_stat_get_autovacuum_count' is unavailable for Sqlite.
- `function.pg_stat_get_backend_activity_start` (Rejected) SQL capability 'function.pg_stat_get_backend_activity_start' is unavailable for Sqlite.
- `function.pg_stat_get_backend_client_port` (Rejected) SQL capability 'function.pg_stat_get_backend_client_port' is unavailable for Sqlite.
- `function.pg_stat_get_backend_dbid` (Rejected) SQL capability 'function.pg_stat_get_backend_dbid' is unavailable for Sqlite.
- `function.pg_stat_get_backend_pid` (Rejected) SQL capability 'function.pg_stat_get_backend_pid' is unavailable for Sqlite.
- `function.pg_stat_get_backend_start` (Rejected) SQL capability 'function.pg_stat_get_backend_start' is unavailable for Sqlite.
- `function.pg_stat_get_backend_userid` (Rejected) SQL capability 'function.pg_stat_get_backend_userid' is unavailable for Sqlite.
- `function.pg_stat_get_backend_wait_event` (Rejected) SQL capability 'function.pg_stat_get_backend_wait_event' is unavailable for Sqlite.
- `function.pg_stat_get_backend_wait_event_type` (Rejected) SQL capability 'function.pg_stat_get_backend_wait_event_type' is unavailable for Sqlite.
- `function.pg_stat_get_backend_xact_start` (Rejected) SQL capability 'function.pg_stat_get_backend_xact_start' is unavailable for Sqlite.
- `function.pg_stat_get_bgwriter_buf_written_clean` (Rejected) SQL capability 'function.pg_stat_get_bgwriter_buf_written_clean' is unavailable for Sqlite.
- `function.pg_stat_get_bgwriter_maxwritten_clean` (Rejected) SQL capability 'function.pg_stat_get_bgwriter_maxwritten_clean' is unavailable for Sqlite.
- `function.pg_stat_get_blocks_fetched` (Rejected) SQL capability 'function.pg_stat_get_blocks_fetched' is unavailable for Sqlite.
- `function.pg_stat_get_blocks_hit` (Rejected) SQL capability 'function.pg_stat_get_blocks_hit' is unavailable for Sqlite.
- `function.pg_stat_get_buf_alloc` (Rejected) SQL capability 'function.pg_stat_get_buf_alloc' is unavailable for Sqlite.
- `function.pg_stat_get_checkpointer_buffers_written` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_buffers_written' is unavailable for Sqlite.
- `function.pg_stat_get_checkpointer_num_requested` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_num_requested' is unavailable for Sqlite.
- `function.pg_stat_get_checkpointer_num_timed` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_num_timed' is unavailable for Sqlite.
- `function.pg_stat_get_checkpointer_restartpoints_performed` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_restartpoints_performed' is unavailable for Sqlite.
- `function.pg_stat_get_checkpointer_restartpoints_requested` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_restartpoints_requested' is unavailable for Sqlite.
- `function.pg_stat_get_checkpointer_restartpoints_timed` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_restartpoints_timed' is unavailable for Sqlite.
- `function.pg_stat_get_checkpointer_sync_time` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_sync_time' is unavailable for Sqlite.
- `function.pg_stat_get_checkpointer_write_time` (Rejected) SQL capability 'function.pg_stat_get_checkpointer_write_time' is unavailable for Sqlite.
- `function.pg_stat_get_db_active_time` (Rejected) SQL capability 'function.pg_stat_get_db_active_time' is unavailable for Sqlite.
- `function.pg_stat_get_db_blk_read_time` (Rejected) SQL capability 'function.pg_stat_get_db_blk_read_time' is unavailable for Sqlite.
- `function.pg_stat_get_db_blk_write_time` (Rejected) SQL capability 'function.pg_stat_get_db_blk_write_time' is unavailable for Sqlite.
- `function.pg_stat_get_db_blocks_fetched` (Rejected) SQL capability 'function.pg_stat_get_db_blocks_fetched' is unavailable for Sqlite.
- `function.pg_stat_get_db_blocks_hit` (Rejected) SQL capability 'function.pg_stat_get_db_blocks_hit' is unavailable for Sqlite.
- `function.pg_stat_get_db_checksum_failures` (Rejected) SQL capability 'function.pg_stat_get_db_checksum_failures' is unavailable for Sqlite.
- `function.pg_stat_get_db_checksum_last_failure` (Rejected) SQL capability 'function.pg_stat_get_db_checksum_last_failure' is unavailable for Sqlite.
- `function.pg_stat_get_db_conflict_all` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_all' is unavailable for Sqlite.
- `function.pg_stat_get_db_conflict_bufferpin` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_bufferpin' is unavailable for Sqlite.
- `function.pg_stat_get_db_conflict_lock` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_lock' is unavailable for Sqlite.
- `function.pg_stat_get_db_conflict_logicalslot` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_logicalslot' is unavailable for Sqlite.
- `function.pg_stat_get_db_conflict_snapshot` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_snapshot' is unavailable for Sqlite.
- `function.pg_stat_get_db_conflict_startup_deadlock` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_startup_deadlock' is unavailable for Sqlite.
- `function.pg_stat_get_db_conflict_tablespace` (Rejected) SQL capability 'function.pg_stat_get_db_conflict_tablespace' is unavailable for Sqlite.
- `function.pg_stat_get_db_deadlocks` (Rejected) SQL capability 'function.pg_stat_get_db_deadlocks' is unavailable for Sqlite.
- `function.pg_stat_get_db_idle_in_transaction_time` (Rejected) SQL capability 'function.pg_stat_get_db_idle_in_transaction_time' is unavailable for Sqlite.
- `function.pg_stat_get_db_numbackends` (Rejected) SQL capability 'function.pg_stat_get_db_numbackends' is unavailable for Sqlite.
- `function.pg_stat_get_db_session_time` (Rejected) SQL capability 'function.pg_stat_get_db_session_time' is unavailable for Sqlite.
- `function.pg_stat_get_db_sessions` (Rejected) SQL capability 'function.pg_stat_get_db_sessions' is unavailable for Sqlite.
- `function.pg_stat_get_db_sessions_abandoned` (Rejected) SQL capability 'function.pg_stat_get_db_sessions_abandoned' is unavailable for Sqlite.
- `function.pg_stat_get_db_sessions_fatal` (Rejected) SQL capability 'function.pg_stat_get_db_sessions_fatal' is unavailable for Sqlite.
- `function.pg_stat_get_db_sessions_killed` (Rejected) SQL capability 'function.pg_stat_get_db_sessions_killed' is unavailable for Sqlite.
- `function.pg_stat_get_db_stat_reset_time` (Rejected) SQL capability 'function.pg_stat_get_db_stat_reset_time' is unavailable for Sqlite.
- `function.pg_stat_get_db_temp_bytes` (Rejected) SQL capability 'function.pg_stat_get_db_temp_bytes' is unavailable for Sqlite.
- `function.pg_stat_get_db_temp_files` (Rejected) SQL capability 'function.pg_stat_get_db_temp_files' is unavailable for Sqlite.
- `function.pg_stat_get_db_tuples_deleted` (Rejected) SQL capability 'function.pg_stat_get_db_tuples_deleted' is unavailable for Sqlite.
- `function.pg_stat_get_db_tuples_fetched` (Rejected) SQL capability 'function.pg_stat_get_db_tuples_fetched' is unavailable for Sqlite.
- `function.pg_stat_get_db_tuples_inserted` (Rejected) SQL capability 'function.pg_stat_get_db_tuples_inserted' is unavailable for Sqlite.
- `function.pg_stat_get_db_tuples_returned` (Rejected) SQL capability 'function.pg_stat_get_db_tuples_returned' is unavailable for Sqlite.
- `function.pg_stat_get_db_tuples_updated` (Rejected) SQL capability 'function.pg_stat_get_db_tuples_updated' is unavailable for Sqlite.
- `function.pg_stat_get_db_xact_commit` (Rejected) SQL capability 'function.pg_stat_get_db_xact_commit' is unavailable for Sqlite.
- `function.pg_stat_get_db_xact_rollback` (Rejected) SQL capability 'function.pg_stat_get_db_xact_rollback' is unavailable for Sqlite.
- `function.pg_stat_get_dead_tuples` (Rejected) SQL capability 'function.pg_stat_get_dead_tuples' is unavailable for Sqlite.
- `function.pg_stat_get_function_calls` (Rejected) SQL capability 'function.pg_stat_get_function_calls' is unavailable for Sqlite.
- `function.pg_stat_get_function_self_time` (Rejected) SQL capability 'function.pg_stat_get_function_self_time' is unavailable for Sqlite.
- `function.pg_stat_get_function_total_time` (Rejected) SQL capability 'function.pg_stat_get_function_total_time' is unavailable for Sqlite.
- `function.pg_stat_get_ins_since_vacuum` (Rejected) SQL capability 'function.pg_stat_get_ins_since_vacuum' is unavailable for Sqlite.
- `function.pg_stat_get_last_analyze_time` (Rejected) SQL capability 'function.pg_stat_get_last_analyze_time' is unavailable for Sqlite.
- `function.pg_stat_get_last_autoanalyze_time` (Rejected) SQL capability 'function.pg_stat_get_last_autoanalyze_time' is unavailable for Sqlite.
- `function.pg_stat_get_last_autovacuum_time` (Rejected) SQL capability 'function.pg_stat_get_last_autovacuum_time' is unavailable for Sqlite.
- `function.pg_stat_get_last_vacuum_time` (Rejected) SQL capability 'function.pg_stat_get_last_vacuum_time' is unavailable for Sqlite.
- `function.pg_stat_get_lastscan` (Rejected) SQL capability 'function.pg_stat_get_lastscan' is unavailable for Sqlite.
- `function.pg_stat_get_live_tuples` (Rejected) SQL capability 'function.pg_stat_get_live_tuples' is unavailable for Sqlite.
- `function.pg_stat_get_mod_since_analyze` (Rejected) SQL capability 'function.pg_stat_get_mod_since_analyze' is unavailable for Sqlite.
- `function.pg_stat_get_numscans` (Rejected) SQL capability 'function.pg_stat_get_numscans' is unavailable for Sqlite.
- `function.pg_stat_get_snapshot_timestamp` (Rejected) SQL capability 'function.pg_stat_get_snapshot_timestamp' is unavailable for Sqlite.
- `function.pg_stat_get_tuples_deleted` (Rejected) SQL capability 'function.pg_stat_get_tuples_deleted' is unavailable for Sqlite.
- `function.pg_stat_get_tuples_fetched` (Rejected) SQL capability 'function.pg_stat_get_tuples_fetched' is unavailable for Sqlite.
- `function.pg_stat_get_tuples_hot_updated` (Rejected) SQL capability 'function.pg_stat_get_tuples_hot_updated' is unavailable for Sqlite.
- `function.pg_stat_get_tuples_inserted` (Rejected) SQL capability 'function.pg_stat_get_tuples_inserted' is unavailable for Sqlite.
- `function.pg_stat_get_tuples_newpage_updated` (Rejected) SQL capability 'function.pg_stat_get_tuples_newpage_updated' is unavailable for Sqlite.
- `function.pg_stat_get_tuples_returned` (Rejected) SQL capability 'function.pg_stat_get_tuples_returned' is unavailable for Sqlite.
- `function.pg_stat_get_tuples_updated` (Rejected) SQL capability 'function.pg_stat_get_tuples_updated' is unavailable for Sqlite.
- `function.pg_stat_get_vacuum_count` (Rejected) SQL capability 'function.pg_stat_get_vacuum_count' is unavailable for Sqlite.
- `function.pg_stat_get_xact_blocks_fetched` (Rejected) SQL capability 'function.pg_stat_get_xact_blocks_fetched' is unavailable for Sqlite.
- `function.pg_stat_get_xact_blocks_hit` (Rejected) SQL capability 'function.pg_stat_get_xact_blocks_hit' is unavailable for Sqlite.
- `function.pg_stat_get_xact_function_calls` (Rejected) SQL capability 'function.pg_stat_get_xact_function_calls' is unavailable for Sqlite.
- `function.pg_stat_get_xact_function_self_time` (Rejected) SQL capability 'function.pg_stat_get_xact_function_self_time' is unavailable for Sqlite.
- `function.pg_stat_get_xact_function_total_time` (Rejected) SQL capability 'function.pg_stat_get_xact_function_total_time' is unavailable for Sqlite.
- `function.pg_stat_get_xact_numscans` (Rejected) SQL capability 'function.pg_stat_get_xact_numscans' is unavailable for Sqlite.
- `function.pg_stat_get_xact_tuples_deleted` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_deleted' is unavailable for Sqlite.
- `function.pg_stat_get_xact_tuples_fetched` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_fetched' is unavailable for Sqlite.
- `function.pg_stat_get_xact_tuples_hot_updated` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_hot_updated' is unavailable for Sqlite.
- `function.pg_stat_get_xact_tuples_inserted` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_inserted' is unavailable for Sqlite.
- `function.pg_stat_get_xact_tuples_newpage_updated` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_newpage_updated' is unavailable for Sqlite.
- `function.pg_stat_get_xact_tuples_returned` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_returned' is unavailable for Sqlite.
- `function.pg_stat_get_xact_tuples_updated` (Rejected) SQL capability 'function.pg_stat_get_xact_tuples_updated' is unavailable for Sqlite.
- `function.pg_statistics_obj_is_visible` (Rejected) SQL capability 'function.pg_statistics_obj_is_visible' is unavailable for Sqlite.
- `function.pg_table_is_visible` (Rejected) SQL capability 'function.pg_table_is_visible' is unavailable for Sqlite.
- `function.pg_table_size` (Rejected) SQL capability 'function.pg_table_size' is unavailable for Sqlite.
- `function.pg_tablespace_size` (Rejected) SQL capability 'function.pg_tablespace_size' is unavailable for Sqlite.
- `function.pg_total_relation_size` (Rejected) SQL capability 'function.pg_total_relation_size' is unavailable for Sqlite.
- `function.pg_trigger_depth` (Rejected) SQL capability 'function.pg_trigger_depth' is unavailable for Sqlite.
- `function.pg_ts_config_is_visible` (Rejected) SQL capability 'function.pg_ts_config_is_visible' is unavailable for Sqlite.
- `function.pg_ts_dict_is_visible` (Rejected) SQL capability 'function.pg_ts_dict_is_visible' is unavailable for Sqlite.
- `function.pg_ts_parser_is_visible` (Rejected) SQL capability 'function.pg_ts_parser_is_visible' is unavailable for Sqlite.
- `function.pg_ts_template_is_visible` (Rejected) SQL capability 'function.pg_ts_template_is_visible' is unavailable for Sqlite.
- `function.pg_type_is_visible` (Rejected) SQL capability 'function.pg_type_is_visible' is unavailable for Sqlite.
- `function.pg_typeof` (Rejected) SQL capability 'function.pg_typeof' is unavailable for Sqlite.
- `function.pg_visible_in_snapshot` (Rejected) SQL capability 'function.pg_visible_in_snapshot' is unavailable for Sqlite.
- `function.pg_wal_lsn_diff` (Rejected) SQL capability 'function.pg_wal_lsn_diff' is unavailable for Sqlite.
- `function.pg_walfile_name` (Rejected) SQL capability 'function.pg_walfile_name' is unavailable for Sqlite.
- `function.phraseto_tsquery` (Rejected) SQL capability 'function.phraseto_tsquery' is unavailable for Sqlite.
- `function.pi` (Rejected) SQL capability 'function.pi' requires SQLite 3.35+ and SQLITE_ENABLE_MATH_FUNCTIONS=1 in the target profile.
- `function.plainto_tsquery` (Rejected) SQL capability 'function.plainto_tsquery' is unavailable for Sqlite.
- `function.point` (Rejected) SQL capability 'function.point' is unavailable for Sqlite.
- `function.polygon` (Rejected) SQL capability 'function.polygon' is unavailable for Sqlite.
- `function.popen` (Rejected) SQL capability 'function.popen' is unavailable for Sqlite.
- `function.position` (Rejected) POSITION source syntax is unavailable for this provider. Canonical two-argument searches use its native equivalent.
- `function.pow` (Rejected) SQL capability 'function.pow' requires SQLite 3.35+ and SQLITE_ENABLE_MATH_FUNCTIONS=1 in the target profile.
- `function.power` (Rejected) SQL capability 'function.power' requires SQLite 3.35+ and SQLITE_ENABLE_MATH_FUNCTIONS=1 in the target profile.
- `function.printf` (Supported) Native-only PRINTF accepts 1 to 127 argument(s). Types and semantics follow the server.
- `function.ps_current_thread_id` (Rejected) SQL capability 'function.ps_current_thread_id' is unavailable for Sqlite.
- `function.ps_thread_id` (Rejected) SQL capability 'function.ps_thread_id' is unavailable for Sqlite.
- `function.qualified` (Rejected) SQLite scalar function-call grammar uses an unqualified function-name; schema-qualified scalar function calls remain fail-closed.
- `function.quantize` (Rejected) SQL capability 'function.quantize' is unavailable for Sqlite.
- `function.querytree` (Rejected) SQL capability 'function.querytree' is unavailable for Sqlite.
- `function.quote` (Supported) Native-only QUOTE accepts 1 argument(s). Types and semantics follow the server.
- `function.quote_ident` (Rejected) SQL capability 'function.quote_ident' is unavailable for Sqlite.
- `function.quote_literal` (Rejected) SQL capability 'function.quote_literal' is unavailable for Sqlite.
- `function.quote_nullable` (Rejected) SQL capability 'function.quote_nullable' is unavailable for Sqlite.
- `function.quoted_identifier` (Supported) Provider-native quoted function identifiers preserve per-part quote intent and case-sensitive identity for same-provider compilation. Cross-provider quoted function identity remains fail-closed because delimiter, case-folding, and namespace semantics are provider-bound.
- `function.quotename` (Rejected) SQL capability 'function.quotename' is unavailable for Sqlite.
- `function.radians` (Rejected) SQL capability 'function.radians' requires SQLite 3.35+ and SQLITE_ENABLE_MATH_FUNCTIONS=1 in the target profile.
- `function.radius` (Rejected) SQL capability 'function.radius' is unavailable for Sqlite.
- `function.random` (Supported) Native RANDOM() with no arguments.
- `function.random_bytes` (Rejected) SQL capability 'function.random_bytes' is unavailable for Sqlite.
- `function.randomblob` (Supported) Native-only RANDOMBLOB accepts 1 argument(s). Types and semantics follow the server.
- `function.range_agg` (Rejected) SQL capability 'function.range_agg' is unavailable for Sqlite.
- `function.range_intersect_agg` (Rejected) SQL capability 'function.range_intersect_agg' is unavailable for Sqlite.
- `function.range_merge` (Rejected) SQL capability 'function.range_merge' is unavailable for Sqlite.
- `function.rank` (Supported) Core models RANK as a Window function with 0 to 0 arguments. Argument, window and provider restrictions still apply.
- `function.raw_to_uuid` (Rejected) SQL capability 'function.raw_to_uuid' is unavailable for Sqlite.
- `function.rawtohex` (Rejected) SQL capability 'function.rawtohex' is unavailable for Sqlite.
- `function.rawtonhex` (Rejected) SQL capability 'function.rawtonhex' is unavailable for Sqlite.
- `function.rdb$role_in_use` (Rejected) SQL capability 'function.rdb$role_in_use' is unavailable for Sqlite.
- `function.regexp_count` (Rejected) SQL capability 'function.regexp_count' is unavailable for Sqlite.
- `function.regexp_instr` (Rejected) SQL capability 'function.regexp_instr' is unavailable for Sqlite.
- `function.regexp_match` (Rejected) SQL capability 'function.regexp_match' is unavailable for Sqlite.
- `function.regexp_replace` (Rejected) SQL capability 'function.regexp_replace' is unavailable for Sqlite.
- `function.regexp_split_to_array` (Rejected) SQL capability 'function.regexp_split_to_array' is unavailable for Sqlite.
- `function.regexp_substr` (Rejected) SQL capability 'function.regexp_substr' is unavailable for Sqlite.
- `function.regr_avgx` (Rejected) SQL capability 'function.regr_avgx' is unavailable for Sqlite.
- `function.regr_avgy` (Rejected) SQL capability 'function.regr_avgy' is unavailable for Sqlite.
- `function.regr_count` (Rejected) SQL capability 'function.regr_count' is unavailable for Sqlite.
- `function.regr_intercept` (Rejected) SQL capability 'function.regr_intercept' is unavailable for Sqlite.
- `function.regr_r2` (Rejected) SQL capability 'function.regr_r2' is unavailable for Sqlite.
- `function.regr_slope` (Rejected) SQL capability 'function.regr_slope' is unavailable for Sqlite.
- `function.regr_sxx` (Rejected) SQL capability 'function.regr_sxx' is unavailable for Sqlite.
- `function.regr_sxy` (Rejected) SQL capability 'function.regr_sxy' is unavailable for Sqlite.
- `function.regr_syy` (Rejected) SQL capability 'function.regr_syy' is unavailable for Sqlite.
- `function.remainder` (Rejected) SQL capability 'function.remainder' is unavailable for Sqlite.
- `function.replace` (Supported) Native-only REPLACE accepts three arguments. Oracle also accepts two. Cross-provider collation, NULL and truncation semantics are not guaranteed.
- `function.reverse` (Rejected) SQL capability 'function.reverse' is unavailable for Sqlite.
- `function.right` (Rejected) SQL capability 'function.right' is unavailable for Sqlite.
- `function.right_shift` (Rejected) SQL capability 'function.right_shift' is unavailable for Sqlite.
- `function.roles_graphml` (Rejected) SQL capability 'function.roles_graphml' is unavailable for Sqlite.
- `function.round` (Supported) Core models ROUND as a Scalar function with 1 to 2 arguments. Argument, window and provider restrictions still apply.
- `function.round.one_argument` (Supported) One-argument ROUND uses an explicit zero scale on SQL Server. Numeric result types and tie handling follow the target.
- `function.round_ties_to_even` (Rejected) SQL capability 'function.round_ties_to_even' is unavailable for Sqlite.
- `function.row_number` (Supported) Core models ROW_NUMBER as a Window function with 0 to 0 arguments. Argument, window and provider restrictions still apply.
- `function.row_security_active` (Rejected) SQL capability 'function.row_security_active' is unavailable for Sqlite.
- `function.rowidtochar` (Rejected) SQL capability 'function.rowidtochar' is unavailable for Sqlite.
- `function.rowidtonchar` (Rejected) SQL capability 'function.rowidtonchar' is unavailable for Sqlite.
- `function.rpad` (Rejected) SQL capability 'function.rpad' is unavailable for Sqlite.
- `function.rtrim` (Supported) Core models RTRIM as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.scale` (Rejected) SQL capability 'function.scale' is unavailable for Sqlite.
- `function.sec_to_time` (Rejected) SQL capability 'function.sec_to_time' is unavailable for Sqlite.
- `function.session_user` (Rejected) SQL capability 'function.session_user' is unavailable for Sqlite.
- `function.set_bit` (Rejected) SQL capability 'function.set_bit' is unavailable for Sqlite.
- `function.set_byte` (Rejected) SQL capability 'function.set_byte' is unavailable for Sqlite.
- `function.set_masklen` (Rejected) SQL capability 'function.set_masklen' is unavailable for Sqlite.
- `function.setweight` (Rejected) SQL capability 'function.setweight' is unavailable for Sqlite.
- `function.sha` (Rejected) SQL capability 'function.sha' is unavailable for Sqlite.
- `function.sha1` (Rejected) SQL capability 'function.sha1' is unavailable for Sqlite.
- `function.sha2` (Rejected) SQL capability 'function.sha2' is unavailable for Sqlite.
- `function.sha224` (Rejected) SQL capability 'function.sha224' is unavailable for Sqlite.
- `function.sha256` (Rejected) SQL capability 'function.sha256' is unavailable for Sqlite.
- `function.sha384` (Rejected) SQL capability 'function.sha384' is unavailable for Sqlite.
- `function.sha512` (Rejected) SQL capability 'function.sha512' is unavailable for Sqlite.
- `function.shobj_description` (Rejected) SQL capability 'function.shobj_description' is unavailable for Sqlite.
- `function.sign` (Rejected) SQL capability 'function.sign' requires SQLite 3.35+.
- `function.similar_to_escape` (Rejected) SQL capability 'function.similar_to_escape' is unavailable for Sqlite.
- `function.sin` (Rejected) SQL capability 'function.sin' requires SQLite 3.35+ and SQLITE_ENABLE_MATH_FUNCTIONS=1 in the target profile.
- `function.sind` (Rejected) SQL capability 'function.sind' is unavailable for Sqlite.
- `function.sinh` (Rejected) SQL capability 'function.sinh' requires SQLite 3.35+ and SQLITE_ENABLE_MATH_FUNCTIONS=1 in the target profile.
- `function.skewness_pop` (Rejected) SQL capability 'function.skewness_pop' is unavailable for Sqlite.
- `function.skewness_samp` (Rejected) SQL capability 'function.skewness_samp' is unavailable for Sqlite.
- `function.slope` (Rejected) SQL capability 'function.slope' is unavailable for Sqlite.
- `function.soundex` (Rejected) SQL capability 'function.soundex' is unavailable for Sqlite.
- `function.space` (Rejected) SQL capability 'function.space' is unavailable for Sqlite.
- `function.split_part` (Rejected) SQL capability 'function.split_part' is unavailable for Sqlite.
- `function.sqlite_compileoption_get` (Supported) Native-only SQLITE_COMPILEOPTION_GET accepts 1 argument(s). Types and semantics follow the server.
- `function.sqlite_compileoption_used` (Supported) Native-only SQLITE_COMPILEOPTION_USED accepts 1 argument(s). Types and semantics follow the server.
- `function.sqlite_source_id` (Supported) Native-only SQLITE_SOURCE_ID accepts 0 argument(s). Types and semantics follow the server.
- `function.sqlite_version` (Supported) Native-only SQLITE_VERSION accepts 0 argument(s). Types and semantics follow the server.
- `function.sqrt` (Rejected) SQL capability 'function.sqrt' requires SQLite 3.35+ and SQLITE_ENABLE_MATH_FUNCTIONS=1 in the target profile.
- `function.square` (Rejected) SQL capability 'function.square' is unavailable for Sqlite.
- `function.st_area` (Rejected) SQL capability 'function.st_area' is unavailable for Sqlite.
- `function.st_asbinary` (Rejected) SQL capability 'function.st_asbinary' is unavailable for Sqlite.
- `function.st_asgeojson` (Rejected) SQL capability 'function.st_asgeojson' is unavailable for Sqlite.
- `function.st_astext` (Rejected) SQL capability 'function.st_astext' is unavailable for Sqlite.
- `function.st_aswkb` (Rejected) SQL capability 'function.st_aswkb' is unavailable for Sqlite.
- `function.st_aswkt` (Rejected) SQL capability 'function.st_aswkt' is unavailable for Sqlite.
- `function.st_buffer` (Rejected) SQL capability 'function.st_buffer' is unavailable for Sqlite.
- `function.st_buffer_strategy` (Rejected) SQL capability 'function.st_buffer_strategy' is unavailable for Sqlite.
- `function.st_centroid` (Rejected) SQL capability 'function.st_centroid' is unavailable for Sqlite.
- `function.st_collect` (Rejected) SQL capability 'function.st_collect' is unavailable for Sqlite.
- `function.st_contains` (Rejected) SQL capability 'function.st_contains' is unavailable for Sqlite.
- `function.st_convexhull` (Rejected) SQL capability 'function.st_convexhull' is unavailable for Sqlite.
- `function.st_crosses` (Rejected) SQL capability 'function.st_crosses' is unavailable for Sqlite.
- `function.st_difference` (Rejected) SQL capability 'function.st_difference' is unavailable for Sqlite.
- `function.st_dimension` (Rejected) SQL capability 'function.st_dimension' is unavailable for Sqlite.
- `function.st_disjoint` (Rejected) SQL capability 'function.st_disjoint' is unavailable for Sqlite.
- `function.st_distance` (Rejected) SQL capability 'function.st_distance' is unavailable for Sqlite.
- `function.st_distance_sphere` (Rejected) SQL capability 'function.st_distance_sphere' is unavailable for Sqlite.
- `function.st_endpoint` (Rejected) SQL capability 'function.st_endpoint' is unavailable for Sqlite.
- `function.st_envelope` (Rejected) SQL capability 'function.st_envelope' is unavailable for Sqlite.
- `function.st_equals` (Rejected) SQL capability 'function.st_equals' is unavailable for Sqlite.
- `function.st_exteriorring` (Rejected) SQL capability 'function.st_exteriorring' is unavailable for Sqlite.
- `function.st_frechetdistance` (Rejected) SQL capability 'function.st_frechetdistance' is unavailable for Sqlite.
- `function.st_geohash` (Rejected) SQL capability 'function.st_geohash' is unavailable for Sqlite.
- `function.st_geomcollfromtext` (Rejected) SQL capability 'function.st_geomcollfromtext' is unavailable for Sqlite.
- `function.st_geomcollfromtxt` (Rejected) SQL capability 'function.st_geomcollfromtxt' is unavailable for Sqlite.
- `function.st_geomcollfromwkb` (Rejected) SQL capability 'function.st_geomcollfromwkb' is unavailable for Sqlite.
- `function.st_geometrycollectionfromtext` (Rejected) SQL capability 'function.st_geometrycollectionfromtext' is unavailable for Sqlite.
- `function.st_geometrycollectionfromwkb` (Rejected) SQL capability 'function.st_geometrycollectionfromwkb' is unavailable for Sqlite.
- `function.st_geometryfromtext` (Rejected) SQL capability 'function.st_geometryfromtext' is unavailable for Sqlite.
- `function.st_geometryfromwkb` (Rejected) SQL capability 'function.st_geometryfromwkb' is unavailable for Sqlite.
- `function.st_geometryn` (Rejected) SQL capability 'function.st_geometryn' is unavailable for Sqlite.
- `function.st_geometrytype` (Rejected) SQL capability 'function.st_geometrytype' is unavailable for Sqlite.
- `function.st_geomfromgeojson` (Rejected) SQL capability 'function.st_geomfromgeojson' is unavailable for Sqlite.
- `function.st_geomfromtext` (Rejected) SQL capability 'function.st_geomfromtext' is unavailable for Sqlite.
- `function.st_geomfromwkb` (Rejected) SQL capability 'function.st_geomfromwkb' is unavailable for Sqlite.
- `function.st_hausdorffdistance` (Rejected) SQL capability 'function.st_hausdorffdistance' is unavailable for Sqlite.
- `function.st_interiorringn` (Rejected) SQL capability 'function.st_interiorringn' is unavailable for Sqlite.
- `function.st_intersection` (Rejected) SQL capability 'function.st_intersection' is unavailable for Sqlite.
- `function.st_intersects` (Rejected) SQL capability 'function.st_intersects' is unavailable for Sqlite.
- `function.st_isclosed` (Rejected) SQL capability 'function.st_isclosed' is unavailable for Sqlite.
- `function.st_isempty` (Rejected) SQL capability 'function.st_isempty' is unavailable for Sqlite.
- `function.st_issimple` (Rejected) SQL capability 'function.st_issimple' is unavailable for Sqlite.
- `function.st_isvalid` (Rejected) SQL capability 'function.st_isvalid' is unavailable for Sqlite.
- `function.st_latfromgeohash` (Rejected) SQL capability 'function.st_latfromgeohash' is unavailable for Sqlite.
- `function.st_latitude` (Rejected) SQL capability 'function.st_latitude' is unavailable for Sqlite.
- `function.st_length` (Rejected) SQL capability 'function.st_length' is unavailable for Sqlite.
- `function.st_linefromtext` (Rejected) SQL capability 'function.st_linefromtext' is unavailable for Sqlite.
- `function.st_linefromwkb` (Rejected) SQL capability 'function.st_linefromwkb' is unavailable for Sqlite.
- `function.st_lineinterpolatepoint` (Rejected) SQL capability 'function.st_lineinterpolatepoint' is unavailable for Sqlite.
- `function.st_lineinterpolatepoints` (Rejected) SQL capability 'function.st_lineinterpolatepoints' is unavailable for Sqlite.
- `function.st_linestringfromtext` (Rejected) SQL capability 'function.st_linestringfromtext' is unavailable for Sqlite.
- `function.st_linestringfromwkb` (Rejected) SQL capability 'function.st_linestringfromwkb' is unavailable for Sqlite.
- `function.st_longfromgeohash` (Rejected) SQL capability 'function.st_longfromgeohash' is unavailable for Sqlite.
- `function.st_longitude` (Rejected) SQL capability 'function.st_longitude' is unavailable for Sqlite.
- `function.st_makeenvelope` (Rejected) SQL capability 'function.st_makeenvelope' is unavailable for Sqlite.
- `function.st_mlinefromtext` (Rejected) SQL capability 'function.st_mlinefromtext' is unavailable for Sqlite.
- `function.st_mlinefromwkb` (Rejected) SQL capability 'function.st_mlinefromwkb' is unavailable for Sqlite.
- `function.st_mpointfromtext` (Rejected) SQL capability 'function.st_mpointfromtext' is unavailable for Sqlite.
- `function.st_mpointfromwkb` (Rejected) SQL capability 'function.st_mpointfromwkb' is unavailable for Sqlite.
- `function.st_mpolyfromtext` (Rejected) SQL capability 'function.st_mpolyfromtext' is unavailable for Sqlite.
- `function.st_mpolyfromwkb` (Rejected) SQL capability 'function.st_mpolyfromwkb' is unavailable for Sqlite.
- `function.st_multilinestringfromtext` (Rejected) SQL capability 'function.st_multilinestringfromtext' is unavailable for Sqlite.
- `function.st_multilinestringfromwkb` (Rejected) SQL capability 'function.st_multilinestringfromwkb' is unavailable for Sqlite.
- `function.st_multipointfromtext` (Rejected) SQL capability 'function.st_multipointfromtext' is unavailable for Sqlite.
- `function.st_multipointfromwkb` (Rejected) SQL capability 'function.st_multipointfromwkb' is unavailable for Sqlite.
- `function.st_multipolygonfromtext` (Rejected) SQL capability 'function.st_multipolygonfromtext' is unavailable for Sqlite.
- `function.st_multipolygonfromwkb` (Rejected) SQL capability 'function.st_multipolygonfromwkb' is unavailable for Sqlite.
- `function.st_numgeometries` (Rejected) SQL capability 'function.st_numgeometries' is unavailable for Sqlite.
- `function.st_numinteriorring` (Rejected) SQL capability 'function.st_numinteriorring' is unavailable for Sqlite.
- `function.st_numinteriorrings` (Rejected) SQL capability 'function.st_numinteriorrings' is unavailable for Sqlite.
- `function.st_numpoints` (Rejected) SQL capability 'function.st_numpoints' is unavailable for Sqlite.
- `function.st_overlaps` (Rejected) SQL capability 'function.st_overlaps' is unavailable for Sqlite.
- `function.st_pointatdistance` (Rejected) SQL capability 'function.st_pointatdistance' is unavailable for Sqlite.
- `function.st_pointfromgeohash` (Rejected) SQL capability 'function.st_pointfromgeohash' is unavailable for Sqlite.
- `function.st_pointfromtext` (Rejected) SQL capability 'function.st_pointfromtext' is unavailable for Sqlite.
- `function.st_pointfromwkb` (Rejected) SQL capability 'function.st_pointfromwkb' is unavailable for Sqlite.
- `function.st_pointn` (Rejected) SQL capability 'function.st_pointn' is unavailable for Sqlite.
- `function.st_polyfromtext` (Rejected) SQL capability 'function.st_polyfromtext' is unavailable for Sqlite.
- `function.st_polyfromwkb` (Rejected) SQL capability 'function.st_polyfromwkb' is unavailable for Sqlite.
- `function.st_polygonfromtext` (Rejected) SQL capability 'function.st_polygonfromtext' is unavailable for Sqlite.
- `function.st_polygonfromwkb` (Rejected) SQL capability 'function.st_polygonfromwkb' is unavailable for Sqlite.
- `function.st_simplify` (Rejected) SQL capability 'function.st_simplify' is unavailable for Sqlite.
- `function.st_srid` (Rejected) SQL capability 'function.st_srid' is unavailable for Sqlite.
- `function.st_startpoint` (Rejected) SQL capability 'function.st_startpoint' is unavailable for Sqlite.
- `function.st_swapxy` (Rejected) SQL capability 'function.st_swapxy' is unavailable for Sqlite.
- `function.st_symdifference` (Rejected) SQL capability 'function.st_symdifference' is unavailable for Sqlite.
- `function.st_touches` (Rejected) SQL capability 'function.st_touches' is unavailable for Sqlite.
- `function.st_transform` (Rejected) SQL capability 'function.st_transform' is unavailable for Sqlite.
- `function.st_union` (Rejected) SQL capability 'function.st_union' is unavailable for Sqlite.
- `function.st_validate` (Rejected) SQL capability 'function.st_validate' is unavailable for Sqlite.
- `function.st_within` (Rejected) SQL capability 'function.st_within' is unavailable for Sqlite.
- `function.st_x` (Rejected) SQL capability 'function.st_x' is unavailable for Sqlite.
- `function.st_y` (Rejected) SQL capability 'function.st_y' is unavailable for Sqlite.
- `function.standard_hash` (Rejected) SQL capability 'function.standard_hash' is unavailable for Sqlite.
- `function.starts_with` (Rejected) SQL capability 'function.starts_with' is unavailable for Sqlite.
- `function.statement_digest` (Rejected) SQL capability 'function.statement_digest' is unavailable for Sqlite.
- `function.statement_digest_text` (Rejected) SQL capability 'function.statement_digest_text' is unavailable for Sqlite.
- `function.statement_timestamp` (Rejected) SQL capability 'function.statement_timestamp' is unavailable for Sqlite.
- `function.stats_mode` (Rejected) SQL capability 'function.stats_mode' is unavailable for Sqlite.
- `function.std` (Rejected) SQL capability 'function.std' is unavailable for Sqlite.
- `function.stddev` (Rejected) SQL capability 'function.stddev' is unavailable for Sqlite.
- `function.stddev_pop` (Rejected) SQL capability 'function.stddev_pop' is unavailable for Sqlite.
- `function.stddev_samp` (Rejected) SQL capability 'function.stddev_samp' is unavailable for Sqlite.
- `function.stdev` (Rejected) SQL capability 'function.stdev' is unavailable for Sqlite.
- `function.stdevp` (Rejected) SQL capability 'function.stdevp' is unavailable for Sqlite.
- `function.str_to_date` (Rejected) SQL capability 'function.str_to_date' is unavailable for Sqlite.
- `function.strcmp` (Rejected) SQL capability 'function.strcmp' is unavailable for Sqlite.
- `function.strftime` (Supported) Native-only STRFTIME accepts 2 to 127 argument(s). Types and semantics follow the server.
- `function.string_agg` (Rejected) Requires SQLite 3.44+.
- `function.string_escape` (Rejected) SQL capability 'function.string_escape' is unavailable for Sqlite.
- `function.string_to_array` (Rejected) SQL capability 'function.string_to_array' is unavailable for Sqlite.
- `function.strip` (Rejected) SQL capability 'function.strip' is unavailable for Sqlite.
- `function.stuff` (Rejected) SQL capability 'function.stuff' is unavailable for Sqlite.
- `function.subdate` (Rejected) SQL capability 'function.subdate' is unavailable for Sqlite.
- `function.substr` (Supported) Native-only SUBSTR accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.substr2` (Rejected) SQL capability 'function.substr2' is unavailable for Sqlite.
- `function.substr4` (Rejected) SQL capability 'function.substr4' is unavailable for Sqlite.
- `function.substrb` (Rejected) SQL capability 'function.substrb' is unavailable for Sqlite.
- `function.substrc` (Rejected) SQL capability 'function.substrc' is unavailable for Sqlite.
- `function.substring` (Supported) Native-only SUBSTRING accepts 2 to 3 argument(s). Types and semantics follow the server.
- `function.substring_index` (Rejected) SQL capability 'function.substring_index' is unavailable for Sqlite.
- `function.subtime` (Rejected) SQL capability 'function.subtime' is unavailable for Sqlite.
- `function.subtype` (Rejected) SQL capability 'function.subtype' requires SQLite 3.9+.
- `function.sum` (Supported) Core models SUM as a Aggregate function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.sys_context` (Rejected) SQL capability 'function.sys_context' is unavailable for Sqlite.
- `function.sys_extract_utc` (Rejected) SQL capability 'function.sys_extract_utc' is unavailable for Sqlite.
- `function.sys_guid` (Rejected) SQL capability 'function.sys_guid' is unavailable for Sqlite.
- `function.system_user` (Rejected) SQL capability 'function.system_user' is unavailable for Sqlite.
- `function.tan` (Rejected) SQL capability 'function.tan' requires SQLite 3.35+ and SQLITE_ENABLE_MATH_FUNCTIONS=1 in the target profile.
- `function.tand` (Rejected) SQL capability 'function.tand' is unavailable for Sqlite.
- `function.tanh` (Rejected) SQL capability 'function.tanh' requires SQLite 3.35+ and SQLITE_ENABLE_MATH_FUNCTIONS=1 in the target profile.
- `function.text` (Rejected) SQL capability 'function.text' is unavailable for Sqlite.
- `function.text_larger` (Rejected) SQL capability 'function.text_larger' is unavailable for Sqlite.
- `function.text_smaller` (Rejected) SQL capability 'function.text_smaller' is unavailable for Sqlite.
- `function.textlen` (Rejected) SQL capability 'function.textlen' is unavailable for Sqlite.
- `function.time` (Supported) Native-only TIME accepts 1 to 127 argument(s). Types and semantics follow the server.
- `function.time_format` (Rejected) SQL capability 'function.time_format' is unavailable for Sqlite.
- `function.time_larger` (Rejected) SQL capability 'function.time_larger' is unavailable for Sqlite.
- `function.time_smaller` (Rejected) SQL capability 'function.time_smaller' is unavailable for Sqlite.
- `function.time_to_sec` (Rejected) SQL capability 'function.time_to_sec' is unavailable for Sqlite.
- `function.timediff` (Rejected) SQL capability 'function.timediff' requires SQLite 3.43+.
- `function.timeofday` (Rejected) SQL capability 'function.timeofday' is unavailable for Sqlite.
- `function.timestamp` (Rejected) SQL capability 'function.timestamp' is unavailable for Sqlite.
- `function.timestamp_larger` (Rejected) SQL capability 'function.timestamp_larger' is unavailable for Sqlite.
- `function.timestamp_smaller` (Rejected) SQL capability 'function.timestamp_smaller' is unavailable for Sqlite.
- `function.timestamptz` (Rejected) SQL capability 'function.timestamptz' is unavailable for Sqlite.
- `function.timestamptz_larger` (Rejected) SQL capability 'function.timestamptz_larger' is unavailable for Sqlite.
- `function.timestamptz_smaller` (Rejected) SQL capability 'function.timestamptz_smaller' is unavailable for Sqlite.
- `function.timetz_larger` (Rejected) SQL capability 'function.timetz_larger' is unavailable for Sqlite.
- `function.timetz_smaller` (Rejected) SQL capability 'function.timetz_smaller' is unavailable for Sqlite.
- `function.timezone` (Rejected) SQL capability 'function.timezone' is unavailable for Sqlite.
- `function.to_ascii` (Rejected) SQL capability 'function.to_ascii' is unavailable for Sqlite.
- `function.to_base64` (Rejected) SQL capability 'function.to_base64' is unavailable for Sqlite.
- `function.to_bin` (Rejected) SQL capability 'function.to_bin' is unavailable for Sqlite.
- `function.to_binary_double` (Rejected) SQL capability 'function.to_binary_double' is unavailable for Sqlite.
- `function.to_binary_float` (Rejected) SQL capability 'function.to_binary_float' is unavailable for Sqlite.
- `function.to_blob` (Rejected) SQL capability 'function.to_blob' is unavailable for Sqlite.
- `function.to_boolean` (Rejected) SQL capability 'function.to_boolean' is unavailable for Sqlite.
- `function.to_char` (Rejected) SQL capability 'function.to_char' is unavailable for Sqlite.
- `function.to_clob` (Rejected) SQL capability 'function.to_clob' is unavailable for Sqlite.
- `function.to_days` (Rejected) SQL capability 'function.to_days' is unavailable for Sqlite.
- `function.to_dsinterval` (Rejected) SQL capability 'function.to_dsinterval' is unavailable for Sqlite.
- `function.to_hex` (Rejected) SQL capability 'function.to_hex' is unavailable for Sqlite.
- `function.to_json` (Rejected) SQL capability 'function.to_json' is unavailable for Sqlite.
- `function.to_jsonb` (Rejected) SQL capability 'function.to_jsonb' is unavailable for Sqlite.
- `function.to_multi_byte` (Rejected) SQL capability 'function.to_multi_byte' is unavailable for Sqlite.
- `function.to_nchar` (Rejected) SQL capability 'function.to_nchar' is unavailable for Sqlite.
- `function.to_nclob` (Rejected) SQL capability 'function.to_nclob' is unavailable for Sqlite.
- `function.to_number` (Rejected) SQL capability 'function.to_number' is unavailable for Sqlite.
- `function.to_oct` (Rejected) SQL capability 'function.to_oct' is unavailable for Sqlite.
- `function.to_regclass` (Rejected) SQL capability 'function.to_regclass' is unavailable for Sqlite.
- `function.to_regcollation` (Rejected) SQL capability 'function.to_regcollation' is unavailable for Sqlite.
- `function.to_regnamespace` (Rejected) SQL capability 'function.to_regnamespace' is unavailable for Sqlite.
- `function.to_regoper` (Rejected) SQL capability 'function.to_regoper' is unavailable for Sqlite.
- `function.to_regoperator` (Rejected) SQL capability 'function.to_regoperator' is unavailable for Sqlite.
- `function.to_regproc` (Rejected) SQL capability 'function.to_regproc' is unavailable for Sqlite.
- `function.to_regprocedure` (Rejected) SQL capability 'function.to_regprocedure' is unavailable for Sqlite.
- `function.to_regrole` (Rejected) SQL capability 'function.to_regrole' is unavailable for Sqlite.
- `function.to_regtype` (Rejected) SQL capability 'function.to_regtype' is unavailable for Sqlite.
- `function.to_regtypemod` (Rejected) SQL capability 'function.to_regtypemod' is unavailable for Sqlite.
- `function.to_seconds` (Rejected) SQL capability 'function.to_seconds' is unavailable for Sqlite.
- `function.to_single_byte` (Rejected) SQL capability 'function.to_single_byte' is unavailable for Sqlite.
- `function.to_timestamp` (Rejected) SQL capability 'function.to_timestamp' is unavailable for Sqlite.
- `function.to_timestamp_tz` (Rejected) SQL capability 'function.to_timestamp_tz' is unavailable for Sqlite.
- `function.to_tsquery` (Rejected) SQL capability 'function.to_tsquery' is unavailable for Sqlite.
- `function.to_tsvector` (Rejected) SQL capability 'function.to_tsvector' is unavailable for Sqlite.
- `function.to_utc_timestamp_tz` (Rejected) SQL capability 'function.to_utc_timestamp_tz' is unavailable for Sqlite.
- `function.to_yminterval` (Rejected) SQL capability 'function.to_yminterval' is unavailable for Sqlite.
- `function.total` (Supported) Native-only TOTAL accepts 1 expression(s) without DISTINCT, FILTER or OVER.
- `function.total_changes` (Supported) Native-only TOTAL_CHANGES accepts 0 argument(s). Types and semantics follow the server.
- `function.totalorder` (Rejected) SQL capability 'function.totalorder' is unavailable for Sqlite.
- `function.transaction_timestamp` (Rejected) SQL capability 'function.transaction_timestamp' is unavailable for Sqlite.
- `function.translate` (Rejected) SQL capability 'function.translate' is unavailable for Sqlite.
- `function.trim` (Supported) Core models TRIM as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.trim_array` (Rejected) SQL capability 'function.trim_array' is unavailable for Sqlite.
- `function.trim_scale` (Rejected) SQL capability 'function.trim_scale' is unavailable for Sqlite.
- `function.trunc` (Rejected) SQL capability 'function.trunc' requires SQLite 3.35+ and SQLITE_ENABLE_MATH_FUNCTIONS=1 in the target profile.
- `function.ts_delete` (Rejected) SQL capability 'function.ts_delete' is unavailable for Sqlite.
- `function.ts_headline` (Rejected) SQL capability 'function.ts_headline' is unavailable for Sqlite.
- `function.ts_rank` (Rejected) SQL capability 'function.ts_rank' is unavailable for Sqlite.
- `function.ts_rank_cd` (Rejected) SQL capability 'function.ts_rank_cd' is unavailable for Sqlite.
- `function.tsmultirange` (Rejected) SQL capability 'function.tsmultirange' is unavailable for Sqlite.
- `function.tsquery_phrase` (Rejected) SQL capability 'function.tsquery_phrase' is unavailable for Sqlite.
- `function.tsrange` (Rejected) SQL capability 'function.tsrange' is unavailable for Sqlite.
- `function.tsrange_subdiff` (Rejected) SQL capability 'function.tsrange_subdiff' is unavailable for Sqlite.
- `function.tstzmultirange` (Rejected) SQL capability 'function.tstzmultirange' is unavailable for Sqlite.
- `function.tstzrange` (Rejected) SQL capability 'function.tstzrange' is unavailable for Sqlite.
- `function.tstzrange_subdiff` (Rejected) SQL capability 'function.tstzrange_subdiff' is unavailable for Sqlite.
- `function.tsvector_to_array` (Rejected) SQL capability 'function.tsvector_to_array' is unavailable for Sqlite.
- `function.txid_current_snapshot` (Rejected) SQL capability 'function.txid_current_snapshot' is unavailable for Sqlite.
- `function.txid_snapshot_xmax` (Rejected) SQL capability 'function.txid_snapshot_xmax' is unavailable for Sqlite.
- `function.txid_snapshot_xmin` (Rejected) SQL capability 'function.txid_snapshot_xmin' is unavailable for Sqlite.
- `function.txid_visible_in_snapshot` (Rejected) SQL capability 'function.txid_visible_in_snapshot' is unavailable for Sqlite.
- `function.typeof` (Supported) Native-only TYPEOF accepts 1 argument(s). Types and semantics follow the server.
- `function.tz_offset` (Rejected) SQL capability 'function.tz_offset' is unavailable for Sqlite.
- `function.ucase` (Rejected) SQL capability 'function.ucase' is unavailable for Sqlite.
- `function.uncompress` (Rejected) SQL capability 'function.uncompress' is unavailable for Sqlite.
- `function.uncompressed_length` (Rejected) SQL capability 'function.uncompressed_length' is unavailable for Sqlite.
- `function.unhex` (Rejected) SQL capability 'function.unhex' requires SQLite 3.42+.
- `function.unicode` (Supported) Native-only UNICODE accepts 1 argument(s). Types and semantics follow the server.
- `function.unicode_assigned` (Rejected) SQL capability 'function.unicode_assigned' is unavailable for Sqlite.
- `function.unicode_char` (Rejected) SQL capability 'function.unicode_char' is unavailable for Sqlite.
- `function.unicode_val` (Rejected) SQL capability 'function.unicode_val' is unavailable for Sqlite.
- `function.unicode_version` (Rejected) SQL capability 'function.unicode_version' is unavailable for Sqlite.
- `function.unistr` (Rejected) SQL capability 'function.unistr' requires SQLite 3.50+.
- `function.unistr_quote` (Rejected) SQL capability 'function.unistr_quote' requires SQLite 3.50+.
- `function.unix_timestamp` (Rejected) SQL capability 'function.unix_timestamp' is unavailable for Sqlite.
- `function.unixepoch` (Rejected) SQL capability 'function.unixepoch' requires SQLite 3.38+.
- `function.unlikely` (Supported) Native-only UNLIKELY accepts 1 argument(s). Types and semantics follow the server.
- `function.updatexml` (Rejected) SQL capability 'function.updatexml' is unavailable for Sqlite.
- `function.upper` (Supported) Core models UPPER as a Scalar function with 1 to 1 arguments. Argument, window and provider restrictions still apply.
- `function.upper_inc` (Rejected) SQL capability 'function.upper_inc' is unavailable for Sqlite.
- `function.upper_inf` (Rejected) SQL capability 'function.upper_inf' is unavailable for Sqlite.
- `function.userenv` (Rejected) SQL capability 'function.userenv' is unavailable for Sqlite.
- `function.uuid` (Rejected) SQL capability 'function.uuid' is unavailable for Sqlite.
- `function.uuid_extract_timestamp` (Rejected) SQL capability 'function.uuid_extract_timestamp' is unavailable for Sqlite.
- `function.uuid_extract_version` (Rejected) SQL capability 'function.uuid_extract_version' is unavailable for Sqlite.
- `function.uuid_short` (Rejected) SQL capability 'function.uuid_short' is unavailable for Sqlite.
- `function.uuid_to_bin` (Rejected) SQL capability 'function.uuid_to_bin' is unavailable for Sqlite.
- `function.uuid_to_char` (Rejected) SQL capability 'function.uuid_to_char' is unavailable for Sqlite.
- `function.uuid_to_raw` (Rejected) SQL capability 'function.uuid_to_raw' is unavailable for Sqlite.
- `function.validate_password_strength` (Rejected) SQL capability 'function.validate_password_strength' is unavailable for Sqlite.
- `function.var` (Rejected) SQL capability 'function.var' is unavailable for Sqlite.
- `function.var_pop` (Rejected) SQL capability 'function.var_pop' is unavailable for Sqlite.
- `function.var_samp` (Rejected) SQL capability 'function.var_samp' is unavailable for Sqlite.
- `function.variance` (Rejected) SQL capability 'function.variance' is unavailable for Sqlite.
- `function.varp` (Rejected) SQL capability 'function.varp' is unavailable for Sqlite.
- `function.vector` (Rejected) SQL capability 'function.vector' is unavailable for Sqlite.
- `function.vector_dimension_count` (Rejected) SQL capability 'function.vector_dimension_count' is unavailable for Sqlite.
- `function.vector_dimension_format` (Rejected) SQL capability 'function.vector_dimension_format' is unavailable for Sqlite.
- `function.vector_distance` (Rejected) SQL capability 'function.vector_distance' is unavailable for Sqlite.
- `function.vector_norm` (Rejected) SQL capability 'function.vector_norm' is unavailable for Sqlite.
- `function.vector_serialize` (Rejected) SQL capability 'function.vector_serialize' is unavailable for Sqlite.
- `function.version` (Rejected) SQL capability 'function.version' is unavailable for Sqlite.
- `function.vsize` (Rejected) SQL capability 'function.vsize' is unavailable for Sqlite.
- `function.websearch_to_tsquery` (Rejected) SQL capability 'function.websearch_to_tsquery' is unavailable for Sqlite.
- `function.weekday` (Rejected) SQL capability 'function.weekday' is unavailable for Sqlite.
- `function.weekofyear` (Rejected) SQL capability 'function.weekofyear' is unavailable for Sqlite.
- `function.width` (Rejected) SQL capability 'function.width' is unavailable for Sqlite.
- `function.width_bucket` (Rejected) SQL capability 'function.width_bucket' is unavailable for Sqlite.
- `function.xid` (Rejected) SQL capability 'function.xid' is unavailable for Sqlite.
- `function.xid8_larger` (Rejected) SQL capability 'function.xid8_larger' is unavailable for Sqlite.
- `function.xid8_smaller` (Rejected) SQL capability 'function.xid8_smaller' is unavailable for Sqlite.
- `function.xml` (Rejected) SQL capability 'function.xml' is unavailable for Sqlite.
- `function.xml_is_well_formed` (Rejected) SQL capability 'function.xml_is_well_formed' is unavailable for Sqlite.
- `function.xml_is_well_formed_content` (Rejected) SQL capability 'function.xml_is_well_formed_content' is unavailable for Sqlite.
- `function.xml_is_well_formed_document` (Rejected) SQL capability 'function.xml_is_well_formed_document' is unavailable for Sqlite.
- `function.xmlagg` (Rejected) SQL capability 'function.xmlagg' is unavailable for Sqlite.
- `function.xmlcdata` (Rejected) SQL capability 'function.xmlcdata' is unavailable for Sqlite.
- `function.xmlcomment` (Rejected) SQL capability 'function.xmlcomment' is unavailable for Sqlite.
- `function.xmlconcat` (Rejected) SQL capability 'function.xmlconcat' is unavailable for Sqlite.
- `function.xmltext` (Rejected) SQL capability 'function.xmltext' is unavailable for Sqlite.
- `function.xpath` (Rejected) SQL capability 'function.xpath' is unavailable for Sqlite.
- `function.xpath_exists` (Rejected) SQL capability 'function.xpath_exists' is unavailable for Sqlite.
- `function.yearweek` (Rejected) SQL capability 'function.yearweek' is unavailable for Sqlite.
- `function.zeroblob` (Supported) Native-only ZEROBLOB accepts 1 argument(s). Types and semantics follow the server.
- `join.full` (Rejected) FULL JOIN follows provider capability rules.
- `join.natural` (Translated) NATURAL JOIN implicit common-column semantics are preserved natively; Core does not invent or expand the schema-dependent predicate.
- `join.right` (Rejected) RIGHT JOIN follows provider capability rules.
- `join.using` (Translated) Named-column JOIN ... USING is represented explicitly in the Core AST and emitted natively for PostgreSQL, MySQL, SQLite, Oracle, and Firebird.
- `json.extract` (Translated) Portable JSON extraction is provider-gated.
- `json.operator.mysql_arrow` (Rejected) MySQL JSON -> source spelling is not valid for this provider.
- `json.operator.mysql_unquoted_arrow` (Rejected) MySQL 5.7.13+ source and target profiles preserve native JSON_UNQUOTE(JSON_EXTRACT(column, constant path)) text semantics; cross-provider lowering remains rejected.
- `json.operator.postgres_arrow` (Rejected) PostgreSQL JSON -> / ->> are provider-native typed operators and remain fail-closed for cross-provider targets.
- `json.path.array_index_extract` (Translated) Constant non-negative array indexes in JSON extraction paths are represented as typed path segments and lower to PostgreSQL JSONB_EXTRACT_PATH or native JSON_EXTRACT.
- `json.path.simple` (Translated) Portable JSON paths require constant paths beginning at $. Simple property chains remain portable wherever the enclosing JSON operation is supported.
- `json.set` (Translated) Portable JSON mutation is provider-gated. Array-index mutation remains fail-closed because missing/out-of-range update semantics differ across providers.
- `numeric.decimal_extended` (Translated) Extended exact decimal values use the provider exact-numeric contract.
- `operator.ilike` (Rejected) Core preserves PostgreSQL ILIKE only for PostgreSQL targets.
- `operator.is_distinct_from` (Supported) Canonical null-safe distinct comparison is emitted with native IS [NOT] DISTINCT FROM syntax.
- `ordering.nulls` (Supported) NULLS FIRST/LAST is emitted natively.
- `ordering.ordinal` (Translated) Statement ORDER BY output positions are typed ordinals.
- `parameter.unbound` (Rejected) Unbound SQL parameters are rejected.
- `provider.source_profile` (Supported) Raw SQL compilation accepts a separate optional source runtime profile for session-dependent and version-dependent source semantics. The source profile provider must match the parsed source dialect and never authorizes target capabilities. MySQL source || is resolved as concatenation only when PIPES_AS_CONCAT or ANSI is explicitly declared; MySQL double-quoted identifiers are accepted only when ANSI_QUOTES or ANSI is explicitly declared. MySQL backslash-containing single-quoted strings and quoted identifiers use ordinary-character semantics only when NO_BACKSLASH_ESCAPES is explicitly declared; ANSI does not imply NO_BACKSLASH_ESCAPES. Under NO_BACKSLASH_ESCAPES, raw MySQL LIKE is accepted only when the source declares an explicit single-character ESCAPE clause; omitting that contract remains fail-closed rather than guessing pattern escape semantics. Raw SQL Server || source spelling remains fail-closed, including SQL Server 2025, until the Core source parser has an explicit T-SQL 17.x precedence/grammar contract. Raw SQLite RIGHT/FULL OUTER JOIN requires source ServerVersion 3.39+, raw SQLite ON CONFLICT UPSERT requires source ServerVersion 3.24+, raw SQLite RETURNING requires source ServerVersion 3.35+, and portable multi-row Firebird DSQL RETURNING requires source ServerVersion 5.0+. Absent or unrelated modes and versions remain fail-closed rather than guessing runtime semantics.
- `provider.target_profile` (Supported) Core accepts optional target runtime metadata including server version, compatibility level, session modes, and session settings. Undeclared target-profile-dependent capabilities remain fail-closed; SQL Server REGEXP_LIKE is enabled only by a declared target profile at compatibility level 170+, SQL Server canonical string concatenation requires runtime proof (ServerVersion 17.x with compatibility level 170+ emits native ||; ServerVersion 14.x+ or an explicit CONCAT_NULL_YIELDS_NULL=ON contract uses +), SQLite RIGHT/FULL OUTER JOIN requires ServerVersion 3.39+, SQLite deterministic ON CONFLICT UPSERT requires ServerVersion 3.24+, SQLite DML RETURNING requires ServerVersion 3.35+, portable multi-row Firebird DSQL RETURNING requires ServerVersion 5.0+, and conditional MySQL assured ON DUPLICATE KEY UPDATE lowering requires ServerVersion 8.0.19+ so Core can use proposed-row aliases instead of deprecated VALUES(column).
- `provider.unique_key_metadata` (Supported) Provider metadata readers inventory PRIMARY and UNIQUE conflict sources across PostgreSQL, MySQL, SQLite, SQL Server, Oracle, and Firebird. Simple enforced full-column keys are distinguishable from partial, expression/computed, prefix, disabled/invalid, or otherwise richer key shapes, and richer enforced keys remain visible instead of being filtered out. This metadata is an assurance prerequisite only; it does not by itself authorize a SQL lowering.
- `regex.match` (Rejected) Regex matching is rejected because no reliable native equivalent is declared.
- `select.apply_join` (Rejected) SQL capability 'select.apply_join' has no proven native syntax for Sqlite.
- `select.basic` (Translated) SELECT/WHERE/GROUP BY/HAVING/ORDER BY and JOIN are represented structurally.
- `select.cte_definition_local` (Translated) A CTE body may declare its own local WITH scope. Core recursively validates and renders each nested scope directly from the canonical AST without hoisting local definitions. Same-name shadowing, positional binding order, and local set-operation bodies with outer ORDER BY/LIMIT/OFFSET are preserved; CTE definitions have no parent correlation scope in the Core binder.
- `select.cte_derived` (Translated) Derived-table-local CTEs preserve lexical scope.
- `select.cte_scalar_root` (Translated) Scalar and EXISTS root CTE set queries preserve correlated outer references, combined output name ordering, and output ordinal ordering.
- `select.cte_scope` (Rejected) For PostgreSQL, MySQL, and SQLite scalar/EXISTS root CTE set queries, Core preserves correlated outer scope for outer ORDER BY/LIMIT/OFFSET when ORDER BY references only combined output names or output ordinals. Richer set-result ORDER BY expressions remain fail-closed because removing the generated _set wrapper is not yet proven scope- and ordering-equivalent for those expressions. Provider-specific nested-WITH support is declared separately by select.cte_derived, select.cte_set_branch, select.cte_scalar_root, and select.cte_definition_local.
- `select.cte_set` (Translated) Root CTEs and set operations are represented structurally.
- `select.cte_set_branch` (Translated) Set-operation branch CTEs preserve lexical scope.
- `select.distinct_on` (Rejected) PostgreSQL first-row-per-group DISTINCT ON semantics have no proven cross-provider lowering and remain fail-closed.
- `select.fetch_percent` (Rejected) SQL capability 'select.fetch_percent' has no proven native or semantics-preserving lowering for Sqlite.
- `select.fetch_with_ties` (Rejected) SQL capability 'select.fetch_with_ties' has no proven native or semantics-preserving lowering for Sqlite.
- `select.lateral_derived` (Rejected) SQL capability 'select.lateral_derived' has no proven native support for Sqlite.
- `select.pivot` (Rejected) PIVOT and UNPIVOT are native only to SQL Server and Oracle.
- `select.recursive_cte` (Rejected) WITH RECURSIVE requires an explicit target ServerVersion; minimum proven version is 3.8.3.
- `select.row_limit` (Translated) Structured Core row-count limits are translated to provider-native target syntax. Raw LIMIT spelling is accepted only for PostgreSQL, MySQL, and SQLite source dialects. PostgreSQL LIMIT ALL is canonicalized to no row-count limit, including LIMIT ALL OFFSET n where only the offset remains; MySQL and SQLite reject LIMIT ALL. MySQL and SQLite additionally accept native LIMIT offset,row_count and canonicalize the first integer to OFFSET and the second to LIMIT; PostgreSQL comma-form LIMIT is rejected. Raw bare OFFSET remains valid PostgreSQL syntax; MySQL and SQLite accept OFFSET only after LIMIT, and comma-form LIMIT cannot be combined with a separate OFFSET clause. PostgreSQL, Oracle, and Firebird raw source may use the modeled SQL-standard integer OFFSET ... ROW(S) and FETCH FIRST/NEXT ... ROW(S) ONLY forms, including FETCH without OFFSET; PostgreSQL may omit ROW/ROWS after OFFSET and may omit the FETCH count, which canonicalizes to one row. Explicit LIMIT and FETCH clauses remain mutually exclusive at the raw source boundary, including LIMIT ALL, matching PostgreSQL's alternative-syntax grammar. SQL Server raw OFFSET/FETCH requires statement-level ORDER BY, FETCH requires a preceding OFFSET, and TOP cannot share the same query scope. Oracle FETCH ... PERCENT is modeled separately by select.fetch_percent as a typed native percentage; percentage expressions beyond numeric literals and non-integer row-count expressions remain fail-closed. FETCH ... WITH TIES is modeled separately by select.fetch_with_ties because its result cardinality can exceed the FETCH count.
- `select.singleton` (Translated) SELECT without FROM preserves singleton-row semantics.
- `select.tablesample` (Rejected) Table sampling is not supported for Sqlite.
- `select.unpivot` (Rejected) PIVOT and UNPIVOT are native only to SQL Server and Oracle.
- `set.except_all` (Rejected) Duplicate-preserving EXCEPT ALL remains fail-closed for this target provider until a provider/version-specific semantic contract is declared.
- `set.intersect_all` (Rejected) Duplicate-preserving INTERSECT ALL remains fail-closed for this target provider until a provider/version-specific semantic contract is declared.
- `temporal.current_keywords` (Supported) CURRENT_DATE/TIME/TIMESTAMP use provider translation where required.
- `temporal.date_arithmetic` (Translated) Date-add units DAY, WEEK, MONTH, QUARTER, YEAR, HOUR, MINUTE, and SECOND are typed in the closed F# AST. PostgreSQL, MySQL, SQL Server, and Firebird have declared lowering for all eight units. Oracle and SQLite currently admit DAY, WEEK, HOUR, MINUTE, and SECOND only; MONTH, QUARTER, and YEAR remain fail-closed because Oracle YEAR-TO-MONTH interval arithmetic can reject invalid rollover dates while SQLite defaults to ceiling rollover and its semantics-preserving floor modifier requires a separately proven SQLite 3.46+ target profile. Raw source grammar includes SQL Server/Firebird DATEADD, MySQL TIMESTAMPADD, SQL Server DATEPART, PostgreSQL DATE_PART, and the existing DATEDIFF families. Cross-provider non-DAY date difference remains fail-closed because provider boundary-counting semantics are not proven equivalent.
- `temporal.date_format` (Translated) Date formatting uses declared provider lowering.
- `temporal.date_only` (Rejected) MySQL DATE(expr) cross-dialect lowering remains fail-closed because untyped string coercion semantics are not proven equivalent.
- `temporal.date_part.clock` (Supported) HOUR, MINUTE, and SECOND are represented canonically. PostgreSQL, MySQL, SQL Server, SQLite, and Firebird have declared target lowering; Firebird uses native EXTRACT with a TIME cast to preserve clock values up to native fractional-second precision. Oracle remains target-gated until operand temporal-type semantics are proven.
- `temporal.date_part.day_of_year` (Supported) PostgreSQL DOY is one-based (1..366); Firebird YEARDAY is zero-based (0..365). Firebird/PostgreSQL cross-targets use bounded SMALLINT +1/-1, while MySQL DAYOFYEAR, SQLite integer-cast STRFTIME('%j') and SQL Server DATEPART(DAYOFYEAR, CAST(value AS DATE)) preserve the source meaning (subtracting one for YEARDAY). Oracle uses TO_NUMBER(TO_CHAR(CAST(value AS DATE), 'DDD', 'NLS_CALENDAR=Gregorian')), subtracting one for YEARDAY. The date operand is emitted once; source grammar remains unchanged.
- `temporal.date_part.iso_week` (Supported) PostgreSQL and Firebird EXTRACT(WEEK), PostgreSQL DATE_PART('week', value), and SQL Server DATEPART(ISO_WEEK/ISOWK/ISOWW, value) use ISO-8601 Monday-first weeks 1..53. MySQL target emits WEEK(date,3), never session-default WEEK; SQLite derives the ordinal week number from the ISO week's Thursday via integer CAST and division, without SQLite 3.46+ %V. SQL Server target uses DATEPART(ISO_WEEK, CAST(value AS DATE)), independent of DATEFIRST for date-valued operands. Oracle target uses TO_NUMBER(TO_CHAR(CAST(value AS DATE), 'IW')) for date-valued operands. Session-dependent SQL Server DATEPART(WEEK/WK/WW), unproven WEEK source functions and other source EXTRACT(WEEK) spellings remain rejected.
- `temporal.date_part.iso_weekday` (Supported) PostgreSQL ISODOW counts Monday=1 through Sunday=7. MySQL WEEKDAY is Monday=0 and lowers with +1; SQLite STRFTIME('%w') is Sunday=0 and lowers with integer modulo +1; Firebird WEEKDAY is Sunday=0 and lowers with MOD(WEEKDAY+6,7)+1 as SMALLINT. SQL Server derives Monday-one numbering from DATEDIFF against 1900-01-01 using normalized modulo, independent of DATEFIRST. Oracle derives Monday-one numbering from Gregorian TRUNC and normalized MOD against DATE '1900-01-01'. Non-PostgreSQL ISODOW source syntax remains rejected.
- `temporal.date_part.iso_year` (Supported) PostgreSQL ISOYEAR is the ISO-8601 week-year, which can differ from calendar YEAR near New Year. MySQL uses YEARWEEK(date,3) DIV 100; SQLite derives the year from the week's Thursday with DATE(...,'-3 days','weekday 4') and casts STRFTIME('%Y') to integer without requiring SQLite 3.46. SQL Server 16.0+ with an explicit target profile derives the Thursday via DATEADD(day,3,DATETRUNC(iso_week,CAST(value AS DATE))); date-valued operands preserve ISO year independently of DATEFIRST. Firebird 5.0+ with an explicit target profile derives the Thursday via nonnegative day offsets from Monday 0001-01-01, integer division by seven, and DATEADD. Oracle uses EXTRACT(YEAR FROM (TRUNC(CAST(value AS DATE),'IW') + 3)) for date-valued operands independent of NLS_CALENDAR. These lowerings emit the date operand once. Missing or older SQL Server and Firebird profiles and non-PostgreSQL ISOYEAR source syntax remain rejected.
- `temporal.date_part.postgres_extended` (Rejected) PostgreSQL-native EXTRACT includes DOW, DOY, ISODOW, ISOYEAR, WEEK, EPOCH, CENTURY, DECADE, MILLENNIUM, JULIAN, MILLISECONDS, MICROSECONDS, TIMEZONE, TIMEZONE_HOUR, and TIMEZONE_MINUTE. Firebird has separately proven WEEK, DOW, ISODOW, DOY and versioned ISOYEAR mappings; MySQL/SQLite have separate WEEK, ISODOW and ISOYEAR target mappings; this aggregate stays rejected outside PostgreSQL because other extended fields have no proven lowering.
- `temporal.date_part.quarter` (Supported) QUARTER is represented canonically. PostgreSQL emits native EXTRACT; MySQL and SQL Server use native quarter/datepart semantics; SQLite derives it from the numeric month; Firebird derives it from EXTRACT(MONTH) with integer arithmetic and a SMALLINT cast (no Firebird 5 dependency). Oracle uses CEIL(EXTRACT(MONTH FROM CAST(value AS DATE)) / 3) for date-valued operands, independent of NLS_CALENDAR; Oracle source EXTRACT(QUARTER) remains rejected.
- `temporal.date_part.sunday_zero_weekday` (Supported) PostgreSQL DOW and Firebird native WEEKDAY number Sunday=0 through Saturday=6. MySQL DAYOFWEEK is Sunday=1 and lowers with -1; SQLite STRFTIME('%w') is Sunday=0 but needs an INTEGER cast. SQL Server derives Sunday-zero numbering from DATEDIFF against 1900-01-07 using normalized modulo. Oracle derives Sunday-zero numbering from Gregorian TRUNC and normalized MOD against DATE '1900-01-07'. MySQL/Oracle source EXTRACT(DOW ...) remains invalid.
- `temporal.formatted_parse` (Rejected) Formatted parse uses declared provider lowering.
- `temporal.offset_timestamp` (Translated) Offset timestamps use the provider declared representation.
- `temporal.standalone_time` (Translated) Standalone TIME follows provider type capability.
- `temporal.typed_literals` (Translated) Structured Core DATE, TIME, and TIMESTAMP values are represented as typed temporal values and bound as provider parameters. Raw typed-literal spelling is source-profiled before AST canonicalization: PostgreSQL accepts DATE, TIME, TIMESTAMP, TIMESTAMP WITH TIME ZONE, and TIMESTAMP WITHOUT TIME ZONE; TIME WITH TIME ZONE remains fail-closed because the Core scalar model has no offset-time representation. MySQL accepts the basic forms (DATE/TIME/TIMESTAMP) but not WITH/WITHOUT TIME ZONE qualifiers; SQLite rejects ANSI typed-literal spelling; Oracle accepts DATE and TIMESTAMP basic spelling but not standalone TIME or the Core TIMESTAMP WITH/WITHOUT TIME ZONE spelling; Firebird accepts basic DATE/TIME/TIMESTAMP spelling, with zone information carried inside the literal value rather than a WITH/WITHOUT TIME ZONE type qualifier; SQL Server rejects ANSI typed-literal spelling and uses string values with CAST/CONVERT instead.
- `transaction.savepoint` (Supported) Static savepoint analysis with provider-specific transaction boundaries. SQL Server uses SAVE TRANSACTION.
- `window.basic` (Translated) OVER with PARTITION BY and ORDER BY is represented structurally.
- `window.exclude` (Supported) SQL capability 'window.exclude' preserves explicit CURRENT ROW/GROUP/TIES/NO OTHERS frame membership natively for PostgreSQL 11+ / SQLite 3.28+. An explicitly older ServerVersion is rejected. Without a profile Core assumes the current-supported-release baseline; Host must attest the actual engine.
- `window.frame` (Translated) ROWS/RANGE frames are represented structurally.
- `window.groups` (Supported) GROUPS counts native ORDER BY peer groups and requires an explicit ORDER BY. Supported for PostgreSQL 11+ and SQLite 3.28+; explicitly older versions are rejected. An omitted profile assumes the Core current-release baseline; Host must attest live runtime.
- `window.null_treatment` (Rejected) SQL capability 'window.null_treatment' is not proven for target provider Sqlite.
- `window.null_treatment.first_last` (Rejected) SQL capability 'window.null_treatment' is not proven for target provider Sqlite.
- `window.null_treatment.ignore` (Rejected) SQL capability 'window.null_treatment' is not proven for target provider Sqlite.
- `window.range_offset` (Supported) Core permits numeric RANGE offsets except on SQL Server. Frame and ordering validation still apply.
