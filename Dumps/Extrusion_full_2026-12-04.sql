--
-- PostgreSQL database dump
--

-- Dumped from database version 17.4
-- Dumped by pg_dump version 17.4

SET statement_timeout = 0;
SET lock_timeout = 0;
SET idle_in_transaction_session_timeout = 0;
SET transaction_timeout = 0;
SET client_encoding = 'UTF8';
SET standard_conforming_strings = on;
SELECT pg_catalog.set_config('search_path', '', false);
SET check_function_bodies = false;
SET xmloption = content;
SET client_min_messages = warning;
SET row_security = off;

DROP DATABASE IF EXISTS "Extrusion";
--
-- Name: Extrusion; Type: DATABASE; Schema: -; Owner: postgres
--

CREATE DATABASE "Extrusion" WITH TEMPLATE = template0 ENCODING = 'UTF8' LOCALE_PROVIDER = libc LOCALE = 'Russian_Russia.1251';


ALTER DATABASE "Extrusion" OWNER TO postgres;

\connect "Extrusion"

SET statement_timeout = 0;
SET lock_timeout = 0;
SET idle_in_transaction_session_timeout = 0;
SET transaction_timeout = 0;
SET client_encoding = 'UTF8';
SET standard_conforming_strings = on;
SELECT pg_catalog.set_config('search_path', '', false);
SET check_function_bodies = false;
SET xmloption = content;
SET client_min_messages = warning;
SET row_security = off;

SET default_tablespace = '';

SET default_table_access_method = heap;

--
-- Name: Barrel; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."Barrel" (
    id bigint NOT NULL,
    name text NOT NULL
)
WITH (autovacuum_enabled='true');


ALTER TABLE public."Barrel" OWNER TO postgres;

--
-- Name: BarrelParametr; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."BarrelParametr" (
    id bigint NOT NULL,
    id_unit bigint NOT NULL,
    designation text NOT NULL,
    name text NOT NULL
)
WITH (autovacuum_enabled='true');


ALTER TABLE public."BarrelParametr" OWNER TO postgres;

--
-- Name: BarrelParametrValue; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."BarrelParametrValue" (
    id_barrel bigint NOT NULL,
    id_parametr bigint NOT NULL,
    value double precision NOT NULL
)
WITH (autovacuum_enabled='true');


ALTER TABLE public."BarrelParametrValue" OWNER TO postgres;

--
-- Name: BarrelParametr_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

ALTER TABLE public."BarrelParametr" ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME public."BarrelParametr_id_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: BarrelPossibleСonfiguration; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."BarrelPossibleСonfiguration" (
    id bigint NOT NULL,
    id_body bigint NOT NULL,
    id_configuration bigint
)
WITH (autovacuum_enabled='true');


ALTER TABLE public."BarrelPossibleСonfiguration" OWNER TO postgres;

--
-- Name: BarrelPossibleСonfiguration_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

ALTER TABLE public."BarrelPossibleСonfiguration" ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME public."BarrelPossibleСonfiguration_id_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: BarrelSection; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."BarrelSection" (
    id bigint NOT NULL,
    name text NOT NULL
)
WITH (autovacuum_enabled='true');


ALTER TABLE public."BarrelSection" OWNER TO postgres;

--
-- Name: BarrelSectionInСonfiguration; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."BarrelSectionInСonfiguration" (
    id bigint NOT NULL,
    id_configuration bigint NOT NULL,
    id_element bigint NOT NULL,
    number smallint NOT NULL
)
WITH (autovacuum_enabled='true');


ALTER TABLE public."BarrelSectionInСonfiguration" OWNER TO postgres;

--
-- Name: BarrelSectionInСonfiguration_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

ALTER TABLE public."BarrelSectionInСonfiguration" ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME public."BarrelSectionInСonfiguration_id_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: BarrelSectionParametr; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."BarrelSectionParametr" (
    id bigint NOT NULL,
    id_unit bigint NOT NULL,
    designation text NOT NULL,
    name text NOT NULL
)
WITH (autovacuum_enabled='true');


ALTER TABLE public."BarrelSectionParametr" OWNER TO postgres;

--
-- Name: BarrelSectionParametrValue; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."BarrelSectionParametrValue" (
    id_element bigint NOT NULL,
    id_parametr bigint NOT NULL,
    value double precision NOT NULL
)
WITH (autovacuum_enabled='true');


ALTER TABLE public."BarrelSectionParametrValue" OWNER TO postgres;

--
-- Name: BarrelSectionParametr_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

ALTER TABLE public."BarrelSectionParametr" ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME public."BarrelSectionParametr_id_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: BarrelSection_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

ALTER TABLE public."BarrelSection" ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME public."BarrelSection_id_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: Barrel_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

ALTER TABLE public."Barrel" ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME public."Barrel_id_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: BarrelСonfiguration; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."BarrelСonfiguration" (
    id bigint NOT NULL,
    name text NOT NULL
)
WITH (autovacuum_enabled='true');


ALTER TABLE public."BarrelСonfiguration" OWNER TO postgres;

--
-- Name: BarrelСonfiguration_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

ALTER TABLE public."BarrelСonfiguration" ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME public."BarrelСonfiguration_id_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: ColorInterval; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."ColorInterval" (
    id bigint NOT NULL,
    film_id bigint NOT NULL,
    "min_delE" real NOT NULL,
    "max_delE" real NOT NULL,
    is_base_color boolean DEFAULT false NOT NULL,
    l real NOT NULL,
    a real NOT NULL,
    b real NOT NULL
);


ALTER TABLE public."ColorInterval" OWNER TO postgres;

--
-- Name: ColorInterval_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

ALTER TABLE public."ColorInterval" ALTER COLUMN id ADD GENERATED BY DEFAULT AS IDENTITY (
    SEQUENCE NAME public."ColorInterval_id_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: Die; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."Die" (
    id bigint NOT NULL,
    name text NOT NULL
)
WITH (autovacuum_enabled='true');


ALTER TABLE public."Die" OWNER TO postgres;

--
-- Name: DieElement; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."DieElement" (
    id bigint NOT NULL,
    name text NOT NULL
)
WITH (autovacuum_enabled='true');


ALTER TABLE public."DieElement" OWNER TO postgres;

--
-- Name: DieElementInСonfiguration; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."DieElementInСonfiguration" (
    id bigint NOT NULL,
    id_die bigint NOT NULL,
    id_element bigint NOT NULL,
    number smallint NOT NULL
)
WITH (autovacuum_enabled='true');


ALTER TABLE public."DieElementInСonfiguration" OWNER TO postgres;

--
-- Name: DieElementInСonfiguration_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

ALTER TABLE public."DieElementInСonfiguration" ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME public."DieElementInСonfiguration_id_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: DieElementParametr; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."DieElementParametr" (
    id bigint NOT NULL,
    id_unit bigint NOT NULL,
    designation text NOT NULL,
    name text NOT NULL
)
WITH (autovacuum_enabled='true');


ALTER TABLE public."DieElementParametr" OWNER TO postgres;

--
-- Name: DieElementParametrValue; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."DieElementParametrValue" (
    id_element bigint NOT NULL,
    id_parametr bigint NOT NULL,
    value double precision NOT NULL
)
WITH (autovacuum_enabled='true');


ALTER TABLE public."DieElementParametrValue" OWNER TO postgres;

--
-- Name: DieElementParametr_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

ALTER TABLE public."DieElementParametr" ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME public."DieElementParametr_id_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: DieElement_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

ALTER TABLE public."DieElement" ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME public."DieElement_id_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: Die_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

ALTER TABLE public."Die" ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME public."Die_id_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: Extruder; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."Extruder" (
    id bigint NOT NULL,
    id_type bigint NOT NULL,
    id_die bigint NOT NULL,
    id_screw1 bigint NOT NULL,
    id_screw2 bigint,
    id_barrel bigint NOT NULL,
    brand text NOT NULL
)
WITH (autovacuum_enabled='true');


ALTER TABLE public."Extruder" OWNER TO postgres;

--
-- Name: ExtruderType; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."ExtruderType" (
    id bigint NOT NULL,
    id_model bigint,
    name text NOT NULL
)
WITH (autovacuum_enabled='true');


ALTER TABLE public."ExtruderType" OWNER TO postgres;

--
-- Name: ExtruderType_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

ALTER TABLE public."ExtruderType" ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME public."ExtruderType_id_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: Extruder_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

ALTER TABLE public."Extruder" ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME public."Extruder_id_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: Film; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."Film" (
    id bigint NOT NULL,
    id_polymer bigint,
    type text NOT NULL,
    "max_delE" double precision DEFAULT 0 NOT NULL
)
WITH (autovacuum_enabled='true');


ALTER TABLE public."Film" OWNER TO postgres;

--
-- Name: Film_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

ALTER TABLE public."Film" ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME public."Film_id_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: MathModel; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."MathModel" (
    id bigint NOT NULL,
    name text NOT NULL
)
WITH (autovacuum_enabled='true');


ALTER TABLE public."MathModel" OWNER TO postgres;

--
-- Name: MathModelCoefficient; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."MathModelCoefficient" (
    id bigint NOT NULL,
    id_unit bigint NOT NULL,
    designation text NOT NULL,
    name text NOT NULL
)
WITH (autovacuum_enabled='true');


ALTER TABLE public."MathModelCoefficient" OWNER TO postgres;

--
-- Name: MathModelCoefficientValue; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."MathModelCoefficientValue" (
    id_model bigint NOT NULL,
    id_coefficient bigint NOT NULL,
    id_polymer bigint NOT NULL,
    value double precision NOT NULL
)
WITH (autovacuum_enabled='true');


ALTER TABLE public."MathModelCoefficientValue" OWNER TO postgres;

--
-- Name: MathModelCoefficient_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

ALTER TABLE public."MathModelCoefficient" ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME public."MathModelCoefficient_id_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: MathModel_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

ALTER TABLE public."MathModel" ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME public."MathModel_id_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: Polymer; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."Polymer" (
    id bigint NOT NULL,
    name text NOT NULL
)
WITH (autovacuum_enabled='true');


ALTER TABLE public."Polymer" OWNER TO postgres;

--
-- Name: PolymerParametr; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."PolymerParametr" (
    id bigint NOT NULL,
    id_unit bigint NOT NULL,
    designation text NOT NULL,
    name text NOT NULL
)
WITH (autovacuum_enabled='true');


ALTER TABLE public."PolymerParametr" OWNER TO postgres;

--
-- Name: PolymerParametrValue; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."PolymerParametrValue" (
    id_polymer bigint NOT NULL,
    id_parametr bigint NOT NULL,
    value double precision NOT NULL
)
WITH (autovacuum_enabled='true');


ALTER TABLE public."PolymerParametrValue" OWNER TO postgres;

--
-- Name: PolymerParametr_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

ALTER TABLE public."PolymerParametr" ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME public."PolymerParametr_id_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: Polymer_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

ALTER TABLE public."Polymer" ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME public."Polymer_id_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: ProcessParametr; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."ProcessParametr" (
    id bigint NOT NULL,
    id_unit bigint NOT NULL,
    designation text NOT NULL,
    name text NOT NULL
)
WITH (autovacuum_enabled='true');


ALTER TABLE public."ProcessParametr" OWNER TO postgres;

--
-- Name: ProcessParametrValue; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."ProcessParametrValue" (
    id_film bigint NOT NULL,
    id_parametr bigint NOT NULL,
    min_value double precision,
    max_value double precision
)
WITH (autovacuum_enabled='true');


ALTER TABLE public."ProcessParametrValue" OWNER TO postgres;

--
-- Name: ProcessParametr_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

ALTER TABLE public."ProcessParametr" ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME public."ProcessParametr_id_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: Scenario; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."Scenario" (
    id bigint NOT NULL,
    id_film bigint NOT NULL,
    id_extruder bigint NOT NULL,
    name text NOT NULL,
    throughput double precision NOT NULL,
    "time" integer NOT NULL
)
WITH (autovacuum_enabled='true');


ALTER TABLE public."Scenario" OWNER TO postgres;

--
-- Name: Scenario_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

ALTER TABLE public."Scenario" ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME public."Scenario_id_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: Screw; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."Screw" (
    id bigint NOT NULL,
    name text NOT NULL
)
WITH (autovacuum_enabled='true');


ALTER TABLE public."Screw" OWNER TO postgres;

--
-- Name: ScrewElement; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."ScrewElement" (
    id bigint NOT NULL,
    name text NOT NULL
)
WITH (autovacuum_enabled='true');


ALTER TABLE public."ScrewElement" OWNER TO postgres;

--
-- Name: ScrewElementInСonfiguration; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."ScrewElementInСonfiguration" (
    id bigint NOT NULL,
    id_configuration bigint NOT NULL,
    id_element bigint NOT NULL,
    number smallint NOT NULL
)
WITH (autovacuum_enabled='true');


ALTER TABLE public."ScrewElementInСonfiguration" OWNER TO postgres;

--
-- Name: ScrewElementInСonfiguration_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

ALTER TABLE public."ScrewElementInСonfiguration" ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME public."ScrewElementInСonfiguration_id_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: ScrewElementParametr; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."ScrewElementParametr" (
    id bigint NOT NULL,
    id_unit bigint NOT NULL,
    designation text NOT NULL,
    name text NOT NULL
)
WITH (autovacuum_enabled='true');


ALTER TABLE public."ScrewElementParametr" OWNER TO postgres;

--
-- Name: ScrewElementParametrValue; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."ScrewElementParametrValue" (
    id_element bigint NOT NULL,
    id_parametr bigint NOT NULL,
    value double precision NOT NULL
)
WITH (autovacuum_enabled='true');


ALTER TABLE public."ScrewElementParametrValue" OWNER TO postgres;

--
-- Name: ScrewElementParametr_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

ALTER TABLE public."ScrewElementParametr" ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME public."ScrewElementParametr_id_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: ScrewElement_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

ALTER TABLE public."ScrewElement" ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME public."ScrewElement_id_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: ScrewParametr; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."ScrewParametr" (
    id bigint NOT NULL,
    id_unit bigint NOT NULL,
    designation text NOT NULL,
    name text NOT NULL
)
WITH (autovacuum_enabled='true');


ALTER TABLE public."ScrewParametr" OWNER TO postgres;

--
-- Name: ScrewParametrValue; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."ScrewParametrValue" (
    id_screw bigint NOT NULL,
    id_parametr bigint NOT NULL,
    value double precision NOT NULL
)
WITH (autovacuum_enabled='true');


ALTER TABLE public."ScrewParametrValue" OWNER TO postgres;

--
-- Name: ScrewParametr_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

ALTER TABLE public."ScrewParametr" ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME public."ScrewParametr_id_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: ScrewPossibleСonfiguration; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."ScrewPossibleСonfiguration" (
    id bigint NOT NULL,
    id_screw bigint NOT NULL,
    id_configuration bigint NOT NULL
)
WITH (autovacuum_enabled='true');


ALTER TABLE public."ScrewPossibleСonfiguration" OWNER TO postgres;

--
-- Name: ScrewPossibleСonfiguration_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

ALTER TABLE public."ScrewPossibleСonfiguration" ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME public."ScrewPossibleСonfiguration_id_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: Screw_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

ALTER TABLE public."Screw" ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME public."Screw_id_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: ScrewСonfiguration; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."ScrewСonfiguration" (
    id bigint NOT NULL,
    name text NOT NULL
)
WITH (autovacuum_enabled='true');


ALTER TABLE public."ScrewСonfiguration" OWNER TO postgres;

--
-- Name: ScrewСonfiguration_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

ALTER TABLE public."ScrewСonfiguration" ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME public."ScrewСonfiguration_id_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: Unit; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public."Unit" (
    id bigint NOT NULL,
    designation text NOT NULL
)
WITH (autovacuum_enabled='true');


ALTER TABLE public."Unit" OWNER TO postgres;

--
-- Name: Unit_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

ALTER TABLE public."Unit" ALTER COLUMN id ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME public."Unit_id_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Data for Name: Barrel; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public."Barrel" (id, name) FROM stdin;
1	Barrel1
5	Barrel2
7	BarrelDual1
\.


--
-- Data for Name: BarrelParametr; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public."BarrelParametr" (id, id_unit, designation, name) FROM stdin;
1	1	Lam_k	EMPTY
\.


--
-- Data for Name: BarrelParametrValue; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public."BarrelParametrValue" (id_barrel, id_parametr, value) FROM stdin;
1	1	12.7
5	1	12.7
7	1	45.4
\.


--
-- Data for Name: BarrelPossibleСonfiguration; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public."BarrelPossibleСonfiguration" (id, id_body, id_configuration) FROM stdin;
1	1	1
5	5	5
7	7	7
\.


--
-- Data for Name: BarrelSection; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public."BarrelSection" (id, name) FROM stdin;
1	Element1
2	Elem2
4	Element22
5	Element23
3	Element21
6	CylinderDual1
7	CylinderDual2
8	CylinderDual3
\.


--
-- Data for Name: BarrelSectionInСonfiguration; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public."BarrelSectionInСonfiguration" (id, id_configuration, id_element, number) FROM stdin;
1	1	1	1
2	1	2	2
14	5	3	1
15	5	4	2
16	5	5	3
18	7	6	1
19	7	7	2
\.


--
-- Data for Name: BarrelSectionParametr; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public."BarrelSectionParametr" (id, id_unit, designation, name) FROM stdin;
1	1	Var_T	E
2	1	L_sec	E
3	1	Del_k_	E
4	1	T_W_k_	E
5	1	Al_W_k_	E
6	1	a_W_k_	E
7	1	Lam_W_k_	E
8	1	Q_W_k_	E
\.


--
-- Data for Name: BarrelSectionParametrValue; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public."BarrelSectionParametrValue" (id_element, id_parametr, value) FROM stdin;
1	1	1
1	5	0
1	6	0
1	7	0
1	8	0
2	8	0
2	7	0
2	6	0
2	5	0
2	1	1
2	2	480
2	3	10
2	4	150
1	2	450
1	3	10
1	4	190
3	2	500
3	3	10
3	5	2000
3	6	1.4e-07
3	7	0.6
3	8	2
4	1	2
4	2	420
4	3	10
4	5	2000
4	6	1.4e-07
4	7	0.6
4	8	2
3	4	201
3	1	2
4	4	171
5	1	2
5	3	10
5	4	121
5	5	2000
5	6	1.4e-07
5	7	0.6
5	8	2
5	2	140
6	2	600
6	3	15
6	4	90
6	5	350
6	6	1.4e-07
6	7	0.6
6	8	2
7	2	430
7	3	15
7	4	90
7	5	350
7	6	1.4e-07
7	7	0.6
7	8	2
8	2	500
8	3	20
8	4	50
8	5	350
8	6	1.4e-07
8	7	0.6
8	8	3
\.


--
-- Data for Name: BarrelСonfiguration; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public."BarrelСonfiguration" (id, name) FROM stdin;
1	BarrelConfiguration
5	BarrelConfiguration
7	BarrelConfigurationDual
\.


--
-- Data for Name: ColorInterval; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public."ColorInterval" (id, film_id, "min_delE", "max_delE", is_base_color, l, a, b) FROM stdin;
2	9	0	0	t	94.677734	-0.01642108	-0.079500675
3	10	0	0	t	94.677734	-0.01642108	-0.079500675
5	9	0	1	f	79.37842	0	1.1920929e-05
6	10	0	1	f	79.37842	0	1.1920929e-05
8	9	1	5	f	40.283245	0	0
9	10	1	5	f	40.283245	0	0
11	9	5	10	f	20.179302	0	0
12	10	5	10	f	20.179302	0	0
14	9	10	100	f	0	0	0
15	10	10	100	f	0	0	0
43	5	0	0	t	94.677734	-0.01642108	-0.079500675
44	5	0	1	f	79.37842	0	1.1920929e-05
45	5	1	5	f	40.283245	0	5.9604645e-06
46	5	5	10	f	20.1793	0	-5.9604645e-06
47	5	10	100	f	-5.9604645e-08	0	0
\.


--
-- Data for Name: Die; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public."Die" (id, name) FROM stdin;
3	Die1
9	Die2
10	DieDual1
11	DieDual2
\.


--
-- Data for Name: DieElement; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public."DieElement" (id, name) FROM stdin;
3	DieElem2
2	DieElem1
5	DieElem3
6	DieElem4
7	DieElem21
8	DieElem22
9	DieElem23
10	DieElem24
11	DieElemDual1
12	DieElemDual2
13	DieElemDual2_1
14	DieElemDual2_2
\.


--
-- Data for Name: DieElementInСonfiguration; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public."DieElementInСonfiguration" (id, id_die, id_element, number) FROM stdin;
2	3	2	1
3	3	3	2
4	3	5	3
5	3	6	4
13	9	7	1
14	9	8	2
15	9	9	3
16	9	10	4
17	10	11	1
18	10	12	2
19	11	13	1
20	11	14	2
\.


--
-- Data for Name: DieElementParametr; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public."DieElementParametr" (id, id_unit, designation, name) FROM stdin;
1	1	PRIZNAK	E
2	1	D_st	E
3	1	D_fin	E
4	1	L_sect	E
5	1	T_st	E
6	1	n_cykle	E
7	1	D_B_st	E
8	1	D_B_fin	E
9	1	Order	E
10	1	W_st	E
11	1	W_fin	E
12	1	H_st	E
13	1	H_fin	E
14	1	T_up	E
15	1	T_dn	E
\.


--
-- Data for Name: DieElementParametrValue; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public."DieElementParametrValue" (id_element, id_parametr, value) FROM stdin;
7	8	0
7	7	0
7	1	1
2	1	1
2	7	0
2	8	0
7	2	90
7	3	20
7	4	120
7	5	115
7	6	60
8	8	0
8	7	0
3	7	89
3	8	4
8	1	1
8	2	20
8	3	20
8	4	40
8	5	115
8	6	20
2	2	60
2	3	10
2	4	80
2	5	120
2	6	40
3	1	1
3	2	10
3	3	10
3	4	10
3	5	120
3	6	10
5	1	2
5	2	12
5	3	20
5	4	50
5	5	120
5	6	50
5	7	4
5	8	14
6	1	2
6	2	20
6	3	20
6	4	20
6	5	120
6	6	20
6	7	14
6	8	14
9	1	2
9	2	20
9	3	120
9	4	100
9	5	110
9	6	50
9	7	8
9	8	114
10	1	2
10	2	120
10	3	120
10	4	50
10	5	110
10	6	25
10	7	114
10	8	114
12	4	50
11	4	300
12	6	25
11	6	150
12	9	2
11	9	1
12	10	100
11	10	80
12	11	100
11	11	100
12	12	8
11	12	80
12	13	8
11	13	8
12	14	90
11	14	90
12	15	90
11	15	90
13	4	300
13	6	150
13	9	1
13	10	80
13	11	100
13	12	80
13	13	8
13	14	90
13	15	90
14	4	50
14	6	25
14	9	2
14	10	100
14	11	100
14	12	8
14	13	8
14	14	90
14	15	90
\.


--
-- Data for Name: Extruder; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public."Extruder" (id, id_type, id_die, id_screw1, id_screw2, id_barrel, brand) FROM stdin;
9	1	9	2	\N	5	Extruder2
10	2	10	1	4	1	ExtruderDual1
12	2	11	6	7	7	ExtruderDual2
7	1	3	1	1	1	Extruder1
\.


--
-- Data for Name: ExtruderType; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public."ExtruderType" (id, id_model, name) FROM stdin;
1	1	Одношнековый
2	2	Двухшнековый
\.


--
-- Data for Name: Film; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public."Film" (id, id_polymer, type, "max_delE") FROM stdin;
5	1	Film1	10
9	4	Film2	10
10	6	FilmDual1	10
\.


--
-- Data for Name: MathModel; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public."MathModel" (id, name) FROM stdin;
1	Одношнековый
2	Двухшнековый
\.


--
-- Data for Name: MathModelCoefficient; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public."MathModelCoefficient" (id, id_unit, designation, name) FROM stdin;
\.


--
-- Data for Name: MathModelCoefficientValue; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public."MathModelCoefficientValue" (id_model, id_coefficient, id_polymer, value) FROM stdin;
\.


--
-- Data for Name: Polymer; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public."Polymer" (id, name) FROM stdin;
1	Polymer1
4	Polymer2
6	PolymerDual1
\.


--
-- Data for Name: PolymerParametr; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public."PolymerParametr" (id, id_unit, designation, name) FROM stdin;
1	1	a_T_	E
3	1	K_PL_	E
4	1	T_PL_	E
5	1	Ro_gran_	E
6	1	Ro_	E
7	1	b_	E
8	1	Mu0_	E
9	1	T0_	E
10	1	m_	E
11	1	Al_scr	E
12	1	Al_kor	E
13	1	T_St	E
2	1	Lam_T_	E
14	1	Mu0_max	E
15	1	T_ini	E
16	1	T_eqv	E
17	1	t_in_eq	E
18	1	t_op_eq	E
\.


--
-- Data for Name: PolymerParametrValue; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public."PolymerParametrValue" (id_polymer, id_parametr, value) FROM stdin;
1	3	0
1	2	0.16
1	4	110
1	5	650
1	6	980
1	7	0.01
1	8	10
1	9	135
1	10	0.505
1	11	100
1	12	100
1	13	50
4	2	0.16
4	3	0
4	4	113
4	5	650
4	6	980
4	7	0.0109
4	8	9.53
4	9	150
4	10	0.445
4	11	100
4	12	100
4	13	50
1	1	8
4	1	8
6	1	1.8e-07
6	2	0.24
6	6	1250
6	7	0.02
6	9	90
6	10	0.15
6	11	100
6	12	100
6	13	60
6	14	90
6	15	30
6	16	151
6	17	40
6	18	540
\.


--
-- Data for Name: ProcessParametr; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public."ProcessParametr" (id, id_unit, designation, name) FROM stdin;
1	1	Fs_max	E
2	1	Id_max	E
3	1	Is0	E
\.


--
-- Data for Name: ProcessParametrValue; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public."ProcessParametrValue" (id_film, id_parametr, min_value, max_value) FROM stdin;
5	1	\N	4
5	2	\N	5
9	1	\N	2
9	2	\N	5
5	3	\N	2000
9	3	\N	4000
10	1	\N	0.1
10	2	\N	5
10	3	\N	0
\.


--
-- Data for Name: Scenario; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public."Scenario" (id, id_film, id_extruder, name, throughput, "time") FROM stdin;
2	5	7	Scen1	40	30
3	9	9	Scena2	40	20
7	5	10	ScenDual1	40	30
8	10	12	ScenDual2	50	30
9	10	12	ScenDual3	50	30
\.


--
-- Data for Name: Screw; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public."Screw" (id, name) FROM stdin;
1	Screw1
2	Screw2
3	ScrewDual_a1
5	ScrewDual1
6	ScrewDual_a2
\.


--
-- Data for Name: ScrewElement; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public."ScrewElement" (id, name) FROM stdin;
1	ScrewElem1
2	ScrewElem2
3	ScrewElem3
4	ScrewElem21
5	ScrewElem22
6	ScrewElem23
7	ScrewElemDual_a1
8	ScrewElemDual_a2
9	ScrewElemDual_a3
10	ScrewElemDual1_1
11	ScrewElemDual1_2
12	ScrewElemDual1_3
13	ScrewElemDual_a2_1
14	ScrewElemDual_a2_2
15	ScrewElemDual_a2_3
\.


--
-- Data for Name: ScrewElementInСonfiguration; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public."ScrewElementInСonfiguration" (id, id_configuration, id_element, number) FROM stdin;
1	1	1	1
2	1	2	2
3	1	3	3
4	2	4	1
5	2	5	2
6	2	6	3
10	3	7	1
11	3	8	2
12	3	9	3
13	5	10	1
14	5	11	2
15	5	12	3
16	6	13	1
17	6	14	2
18	6	15	3
\.


--
-- Data for Name: ScrewElementParametr; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public."ScrewElementParametr" (id, id_unit, designation, name) FROM stdin;
1	1	S_Type	E
2	1	D_st	E
3	1	D_fin	E
4	1	L_sect	E
5	1	H_st	E
6	1	H_fin	E
7	1	R_or_L	E
8	1	n_Line	E
9	1	step_	E
10	1	e_st	E
11	1	e_fin	E
12	1	delta	E
13	1	d_Fi	E
14	1	W_a	E
15	1	n_cykle	E
16	1	Monolit	E
\.


--
-- Data for Name: ScrewElementParametrValue; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public."ScrewElementParametrValue" (id_element, id_parametr, value) FROM stdin;
1	1	1
1	7	1
1	14	0
1	15	0
6	2	90
6	3	90
6	4	100
6	5	6
6	6	6
6	8	1
6	9	30
6	10	12
6	11	8
6	12	0.1
2	14	0
2	13	0
2	7	1
2	15	4
1	2	90
1	3	90
1	4	450
1	5	12
1	6	5
1	8	1
1	9	90
1	10	15
1	11	15
1	12	0.05
1	13	0
2	1	1
2	2	90
2	3	90
2	4	350
2	5	5
2	6	5
2	8	1
2	9	90
2	10	15
2	11	15
2	12	0.1
3	8	0
3	7	1
3	9	0
3	10	0
3	11	0
3	12	0
3	13	0
3	14	0
3	1	2
3	2	90
3	3	90
3	4	100
3	5	6
3	6	6
3	15	20
4	1	1
4	7	1
4	13	0
4	14	0
4	15	0
4	2	90
4	3	90
4	4	600
4	5	15
4	6	6
4	8	1
4	9	90
4	10	14
4	11	14
4	12	0.02
5	15	0
5	14	0
5	13	0
5	7	1
5	1	1
5	2	90
5	3	90
5	4	350
5	5	6
5	6	6
5	8	1
5	9	70
5	10	14
5	11	12
5	12	0.02
6	15	0
6	14	0
6	13	0
6	7	1
6	1	1
9	1	2
8	1	1
7	1	1
9	2	90
8	2	90
7	2	90
9	3	60
8	3	90
7	3	90
9	4	100
8	4	200
7	4	700
9	5	10
8	5	10
7	5	16
9	6	8
8	6	10
7	6	10
9	7	0
8	7	1
7	7	1
9	8	0
8	8	1
7	8	1
9	9	0
8	9	80
7	9	90
9	10	0
8	10	12
7	10	12
9	11	0
8	11	12
7	11	12
9	12	0
8	12	0.01
7	12	0.1
9	13	0
8	13	0
7	13	180
9	14	0
8	14	0
7	14	3
9	15	50
8	15	0
7	15	0
10	1	1
10	2	90
10	3	90
10	4	700
10	5	12
10	6	10
10	7	1
10	8	1
10	9	90
10	10	15
10	11	15
10	12	0.1
10	13	0
10	14	3
10	15	0
10	16	1
11	1	1
11	2	90
11	3	90
11	4	200
11	5	10
11	6	10
11	7	1
11	8	1
11	9	80
11	10	15
11	11	15
11	12	0.01
11	13	0
11	14	0
11	15	0
11	16	1
12	1	2
12	2	90
12	3	60
12	4	100
12	5	10
12	6	8
12	7	0
12	8	0
12	9	0
12	10	0
12	11	0
12	12	0
12	13	0
12	14	0
12	15	50
12	16	1
13	1	1
13	2	90
13	3	90
13	4	700
13	5	16
13	6	10
13	7	1
13	8	1
13	9	90
13	10	12
13	11	12
13	12	0.1
13	13	180
13	14	3
13	15	0
13	16	1
14	1	1
14	2	90
14	3	90
14	4	200
14	5	10
14	6	10
14	7	1
14	8	1
14	9	80
14	10	12
14	11	12
14	12	0.01
14	13	0
14	14	0
14	15	0
14	16	1
15	1	2
15	2	90
15	3	60
15	4	100
15	5	10
15	6	8
15	7	0
15	8	0
15	9	0
15	10	0
15	11	0
15	12	0
15	13	0
15	14	0
15	15	50
15	16	1
\.


--
-- Data for Name: ScrewParametr; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public."ScrewParametr" (id, id_unit, designation, name) FROM stdin;
4	1	N_	E
5	1	Lam_s	E
6	1	Var_Tscr	E
7	1	T_scr	E
8	1	Del_s	E
9	1	Al_W_s	E
10	1	T_W_s	E
11	1	a_W	E
12	1	Lam_W	E
13	1	Q_W_s	E
14	1	n_Integr	E
15	1	Del_s_a	E
16	1	Al_W_s_a	E
17	1	T_W_s_a	E
18	1	a_W_a	E
19	1	Lam_W_a	E
20	1	Q_W_s_a	E
\.


--
-- Data for Name: ScrewParametrValue; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public."ScrewParametrValue" (id_screw, id_parametr, value) FROM stdin;
1	6	2
1	7	90
1	4	10
1	5	12.7
1	8	10
1	9	1
1	10	120
1	11	2e-05
1	12	0.026
1	13	2
1	14	200
2	4	60
2	5	12.7
2	6	2
2	8	10
2	9	1
2	10	115
2	11	2e-05
2	12	0.026
2	13	2
2	14	200
2	7	140
5	4	10
5	5	45.4
5	7	0
5	8	10
5	9	0.1
5	10	90
5	11	2e-05
5	12	0.026
5	13	2
5	14	250
5	15	10
5	16	0.1
5	17	90
5	18	2e-05
5	19	0.026
5	20	2
6	4	10
6	5	45.4
6	7	0
6	8	10
6	9	0.1
6	10	90
6	11	2e-05
6	12	0.026
6	13	2
6	14	250
6	15	10
6	16	0.1
6	17	90
6	18	2e-05
6	19	0.026
6	20	2
\.


--
-- Data for Name: ScrewPossibleСonfiguration; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public."ScrewPossibleСonfiguration" (id, id_screw, id_configuration) FROM stdin;
1	1	1
2	2	2
4	3	3
6	5	5
7	6	6
\.


--
-- Data for Name: ScrewСonfiguration; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public."ScrewСonfiguration" (id, name) FROM stdin;
1	ScrewConfiguration
2	ScrewConfiguration
3	ScrewConfigurationDual_a1
5	ScrewConfigurationDual
6	ScrewConfigurationDual_a
\.


--
-- Data for Name: Unit; Type: TABLE DATA; Schema: public; Owner: postgres
--

COPY public."Unit" (id, designation) FROM stdin;
1	empty
\.


--
-- Name: BarrelParametr_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public."BarrelParametr_id_seq"', 1, true);


--
-- Name: BarrelPossibleСonfiguration_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public."BarrelPossibleСonfiguration_id_seq"', 7, true);


--
-- Name: BarrelSectionInСonfiguration_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public."BarrelSectionInСonfiguration_id_seq"', 20, true);


--
-- Name: BarrelSectionParametr_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public."BarrelSectionParametr_id_seq"', 8, true);


--
-- Name: BarrelSection_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public."BarrelSection_id_seq"', 8, true);


--
-- Name: Barrel_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public."Barrel_id_seq"', 7, true);


--
-- Name: BarrelСonfiguration_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public."BarrelСonfiguration_id_seq"', 7, true);


--
-- Name: ColorInterval_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public."ColorInterval_id_seq"', 47, true);


--
-- Name: DieElementInСonfiguration_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public."DieElementInСonfiguration_id_seq"', 20, true);


--
-- Name: DieElementParametr_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public."DieElementParametr_id_seq"', 15, true);


--
-- Name: DieElement_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public."DieElement_id_seq"', 14, true);


--
-- Name: Die_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public."Die_id_seq"', 11, true);


--
-- Name: ExtruderType_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public."ExtruderType_id_seq"', 2, true);


--
-- Name: Extruder_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public."Extruder_id_seq"', 12, true);


--
-- Name: Film_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public."Film_id_seq"', 10, true);


--
-- Name: MathModelCoefficient_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public."MathModelCoefficient_id_seq"', 1, false);


--
-- Name: MathModel_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public."MathModel_id_seq"', 2, true);


--
-- Name: PolymerParametr_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public."PolymerParametr_id_seq"', 18, true);


--
-- Name: Polymer_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public."Polymer_id_seq"', 6, true);


--
-- Name: ProcessParametr_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public."ProcessParametr_id_seq"', 3, true);


--
-- Name: Scenario_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public."Scenario_id_seq"', 9, true);


--
-- Name: ScrewElementInСonfiguration_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public."ScrewElementInСonfiguration_id_seq"', 18, true);


--
-- Name: ScrewElementParametr_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public."ScrewElementParametr_id_seq"', 16, true);


--
-- Name: ScrewElement_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public."ScrewElement_id_seq"', 15, true);


--
-- Name: ScrewParametr_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public."ScrewParametr_id_seq"', 20, true);


--
-- Name: ScrewPossibleСonfiguration_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public."ScrewPossibleСonfiguration_id_seq"', 7, true);


--
-- Name: Screw_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public."Screw_id_seq"', 6, true);


--
-- Name: ScrewСonfiguration_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public."ScrewСonfiguration_id_seq"', 6, true);


--
-- Name: Unit_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public."Unit_id_seq"', 1, true);


--
-- Name: ColorInterval ColorInterval_pkey; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."ColorInterval"
    ADD CONSTRAINT "ColorInterval_pkey" PRIMARY KEY (id);


--
-- Name: Barrel PK_Barrel; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."Barrel"
    ADD CONSTRAINT "PK_Barrel" PRIMARY KEY (id);


--
-- Name: BarrelParametr PK_BarrelParametr; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."BarrelParametr"
    ADD CONSTRAINT "PK_BarrelParametr" PRIMARY KEY (id);


--
-- Name: BarrelParametrValue PK_BarrelParametrValue; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."BarrelParametrValue"
    ADD CONSTRAINT "PK_BarrelParametrValue" PRIMARY KEY (id_barrel, id_parametr);


--
-- Name: BarrelPossibleСonfiguration PK_BarrelPossibleСonfiguration; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."BarrelPossibleСonfiguration"
    ADD CONSTRAINT "PK_BarrelPossibleСonfiguration" PRIMARY KEY (id);


--
-- Name: BarrelSection PK_BarrelSection; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."BarrelSection"
    ADD CONSTRAINT "PK_BarrelSection" PRIMARY KEY (id);


--
-- Name: BarrelSectionInСonfiguration PK_BarrelSectionInСonfiguration; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."BarrelSectionInСonfiguration"
    ADD CONSTRAINT "PK_BarrelSectionInСonfiguration" PRIMARY KEY (id);


--
-- Name: BarrelSectionParametr PK_BarrelSectionParametr; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."BarrelSectionParametr"
    ADD CONSTRAINT "PK_BarrelSectionParametr" PRIMARY KEY (id);


--
-- Name: BarrelSectionParametrValue PK_BarrelSectionParametrValue; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."BarrelSectionParametrValue"
    ADD CONSTRAINT "PK_BarrelSectionParametrValue" PRIMARY KEY (id_parametr, id_element);


--
-- Name: BarrelСonfiguration PK_BarrelСonfiguration; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."BarrelСonfiguration"
    ADD CONSTRAINT "PK_BarrelСonfiguration" PRIMARY KEY (id);


--
-- Name: Die PK_Die; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."Die"
    ADD CONSTRAINT "PK_Die" PRIMARY KEY (id);


--
-- Name: DieElement PK_DieElement; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."DieElement"
    ADD CONSTRAINT "PK_DieElement" PRIMARY KEY (id);


--
-- Name: DieElementInСonfiguration PK_DieElementInСonfiguration; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."DieElementInСonfiguration"
    ADD CONSTRAINT "PK_DieElementInСonfiguration" PRIMARY KEY (id);


--
-- Name: DieElementParametr PK_DieElementParametr; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."DieElementParametr"
    ADD CONSTRAINT "PK_DieElementParametr" PRIMARY KEY (id);


--
-- Name: DieElementParametrValue PK_DieElementParametrValue; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."DieElementParametrValue"
    ADD CONSTRAINT "PK_DieElementParametrValue" PRIMARY KEY (id_parametr, id_element);


--
-- Name: Extruder PK_Extruder; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."Extruder"
    ADD CONSTRAINT "PK_Extruder" PRIMARY KEY (id);


--
-- Name: ExtruderType PK_ExtruderType; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."ExtruderType"
    ADD CONSTRAINT "PK_ExtruderType" PRIMARY KEY (id);


--
-- Name: Film PK_Film; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."Film"
    ADD CONSTRAINT "PK_Film" PRIMARY KEY (id);


--
-- Name: MathModel PK_MathModel; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."MathModel"
    ADD CONSTRAINT "PK_MathModel" PRIMARY KEY (id);


--
-- Name: MathModelCoefficient PK_MathModelCoefficient; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."MathModelCoefficient"
    ADD CONSTRAINT "PK_MathModelCoefficient" PRIMARY KEY (id);


--
-- Name: MathModelCoefficientValue PK_MathModelCoefficientValue; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."MathModelCoefficientValue"
    ADD CONSTRAINT "PK_MathModelCoefficientValue" PRIMARY KEY (id_model, id_coefficient, id_polymer);


--
-- Name: Polymer PK_Polymer; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."Polymer"
    ADD CONSTRAINT "PK_Polymer" PRIMARY KEY (id);


--
-- Name: PolymerParametr PK_PolymerParametr; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."PolymerParametr"
    ADD CONSTRAINT "PK_PolymerParametr" PRIMARY KEY (id);


--
-- Name: PolymerParametrValue PK_PolymerParametrValue; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."PolymerParametrValue"
    ADD CONSTRAINT "PK_PolymerParametrValue" PRIMARY KEY (id_polymer, id_parametr);


--
-- Name: ProcessParametr PK_ProcessParametr; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."ProcessParametr"
    ADD CONSTRAINT "PK_ProcessParametr" PRIMARY KEY (id);


--
-- Name: ProcessParametrValue PK_ProcessParametrValue; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."ProcessParametrValue"
    ADD CONSTRAINT "PK_ProcessParametrValue" PRIMARY KEY (id_film, id_parametr);


--
-- Name: Scenario PK_Scenario; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."Scenario"
    ADD CONSTRAINT "PK_Scenario" PRIMARY KEY (id);


--
-- Name: Screw PK_Screw; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."Screw"
    ADD CONSTRAINT "PK_Screw" PRIMARY KEY (id);


--
-- Name: ScrewElement PK_ScrewElement; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."ScrewElement"
    ADD CONSTRAINT "PK_ScrewElement" PRIMARY KEY (id);


--
-- Name: ScrewElementInСonfiguration PK_ScrewElementInСonfiguration; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."ScrewElementInСonfiguration"
    ADD CONSTRAINT "PK_ScrewElementInСonfiguration" PRIMARY KEY (id);


--
-- Name: ScrewElementParametr PK_ScrewElementParametr; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."ScrewElementParametr"
    ADD CONSTRAINT "PK_ScrewElementParametr" PRIMARY KEY (id);


--
-- Name: ScrewElementParametrValue PK_ScrewElementParametrValue; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."ScrewElementParametrValue"
    ADD CONSTRAINT "PK_ScrewElementParametrValue" PRIMARY KEY (id_parametr, id_element);


--
-- Name: ScrewParametr PK_ScrewParametr; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."ScrewParametr"
    ADD CONSTRAINT "PK_ScrewParametr" PRIMARY KEY (id);


--
-- Name: ScrewParametrValue PK_ScrewParametrValue; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."ScrewParametrValue"
    ADD CONSTRAINT "PK_ScrewParametrValue" PRIMARY KEY (id_screw, id_parametr);


--
-- Name: ScrewPossibleСonfiguration PK_ScrewPossibleСonfiguration; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."ScrewPossibleСonfiguration"
    ADD CONSTRAINT "PK_ScrewPossibleСonfiguration" PRIMARY KEY (id);


--
-- Name: ScrewСonfiguration PK_ScrewСonfiguration; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."ScrewСonfiguration"
    ADD CONSTRAINT "PK_ScrewСonfiguration" PRIMARY KEY (id);


--
-- Name: Unit PK_Unit; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."Unit"
    ADD CONSTRAINT "PK_Unit" PRIMARY KEY (id);


--
-- Name: ExtruderIndex; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "ExtruderIndex" ON public."Scenario" USING btree (id_extruder);


--
-- Name: FilmIndex; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "FilmIndex" ON public."Scenario" USING btree (id_film);


--
-- Name: IX_Body; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_Body" ON public."BarrelPossibleСonfiguration" USING btree (id_body);


--
-- Name: IX_Configuration; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_Configuration" ON public."BarrelPossibleСonfiguration" USING btree (id_configuration);


--
-- Name: IX_Die; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_Die" ON public."DieElementInСonfiguration" USING btree (id_die);


--
-- Name: IX_Element; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_Element" ON public."ScrewElementInСonfiguration" USING btree (id_element);


--
-- Name: IX_Element111; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_Element111" ON public."DieElementInСonfiguration" USING btree (id_element);


--
-- Name: IX_Parametr3; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_Parametr3" ON public."DieElementParametr" USING btree (id_unit);


--
-- Name: IX_Relationship13; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_Relationship13" ON public."MathModelCoefficient" USING btree (id_unit);


--
-- Name: IX_Relationship2; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_Relationship2" ON public."ExtruderType" USING btree (id_model);


--
-- Name: IX_Relationship21; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_Relationship21" ON public."BarrelSectionParametr" USING btree (id_unit);


--
-- Name: IX_Relationship211; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_Relationship211" ON public."BarrelParametr" USING btree (id_unit);


--
-- Name: IX_Relationship23; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_Relationship23" ON public."Extruder" USING btree (id_screw2);


--
-- Name: IX_Relationship24; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_Relationship24" ON public."Extruder" USING btree (id_screw1);


--
-- Name: IX_Relationship25; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_Relationship25" ON public."Extruder" USING btree (id_die);


--
-- Name: IX_Relationship26; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_Relationship26" ON public."Extruder" USING btree (id_barrel);


--
-- Name: IX_Relationship3; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_Relationship3" ON public."Extruder" USING btree (id_type);


--
-- Name: IX_Relationship34; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_Relationship34" ON public."ScrewElementParametr" USING btree (id_unit);


--
-- Name: IX_Relationship4; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_Relationship4" ON public."ScrewParametr" USING btree (id_unit);


--
-- Name: IX_Relationship401; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_Relationship401" ON public."ColorInterval" USING btree (film_id);


--
-- Name: IX_Relationship5; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_Relationship5" ON public."PolymerParametr" USING btree (id_unit);


--
-- Name: IX_Relationship6; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_Relationship6" ON public."Film" USING btree (id_polymer);


--
-- Name: IX_Relationship7; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_Relationship7" ON public."ProcessParametr" USING btree (id_unit);


--
-- Name: IX_Screw; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_Screw" ON public."ScrewPossibleСonfiguration" USING btree (id_screw);


--
-- Name: IX_Section; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_Section" ON public."BarrelSectionInСonfiguration" USING btree (id_element);


--
-- Name: IX_Сonfiguration; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_Сonfiguration" ON public."BarrelSectionInСonfiguration" USING btree (id_configuration);


--
-- Name: IX_Сonfiguration11111; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_Сonfiguration11111" ON public."ScrewElementInСonfiguration" USING btree (id_configuration);


--
-- Name: IX_Сonfiguration22222; Type: INDEX; Schema: public; Owner: postgres
--

CREATE INDEX "IX_Сonfiguration22222" ON public."ScrewPossibleСonfiguration" USING btree (id_configuration);


--
-- Name: BarrelPossibleСonfiguration Barrel; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."BarrelPossibleСonfiguration"
    ADD CONSTRAINT "Barrel" FOREIGN KEY (id_body) REFERENCES public."Barrel"(id);


--
-- Name: BarrelParametrValue Barrel; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."BarrelParametrValue"
    ADD CONSTRAINT "Barrel" FOREIGN KEY (id_barrel) REFERENCES public."Barrel"(id);


--
-- Name: Extruder BodyConfiguration; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."Extruder"
    ADD CONSTRAINT "BodyConfiguration" FOREIGN KEY (id_barrel) REFERENCES public."BarrelPossibleСonfiguration"(id);


--
-- Name: ColorInterval ColorInterval_film_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."ColorInterval"
    ADD CONSTRAINT "ColorInterval_film_id_fkey" FOREIGN KEY (film_id) REFERENCES public."Film"(id) ON DELETE CASCADE;


--
-- Name: BarrelPossibleСonfiguration Configuration; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."BarrelPossibleСonfiguration"
    ADD CONSTRAINT "Configuration" FOREIGN KEY (id_configuration) REFERENCES public."BarrelСonfiguration"(id);


--
-- Name: DieElementInСonfiguration Die; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."DieElementInСonfiguration"
    ADD CONSTRAINT "Die" FOREIGN KEY (id_die) REFERENCES public."Die"(id);


--
-- Name: ScrewElementInСonfiguration Element; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."ScrewElementInСonfiguration"
    ADD CONSTRAINT "Element" FOREIGN KEY (id_element) REFERENCES public."ScrewElement"(id);


--
-- Name: ScrewElementParametrValue Element; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."ScrewElementParametrValue"
    ADD CONSTRAINT "Element" FOREIGN KEY (id_element) REFERENCES public."ScrewElement"(id);


--
-- Name: DieElementParametrValue Element; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."DieElementParametrValue"
    ADD CONSTRAINT "Element" FOREIGN KEY (id_element) REFERENCES public."DieElement"(id);


--
-- Name: DieElementInСonfiguration Element; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."DieElementInСonfiguration"
    ADD CONSTRAINT "Element" FOREIGN KEY (id_element) REFERENCES public."DieElement"(id);


--
-- Name: Scenario Extruder; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."Scenario"
    ADD CONSTRAINT "Extruder" FOREIGN KEY (id_extruder) REFERENCES public."Extruder"(id);


--
-- Name: ProcessParametrValue Film; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."ProcessParametrValue"
    ADD CONSTRAINT "Film" FOREIGN KEY (id_film) REFERENCES public."Film"(id);


--
-- Name: Scenario Film; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."Scenario"
    ADD CONSTRAINT "Film" FOREIGN KEY (id_film) REFERENCES public."Film"(id);


--
-- Name: Extruder HeadConfiguration; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."Extruder"
    ADD CONSTRAINT "HeadConfiguration" FOREIGN KEY (id_die) REFERENCES public."Die"(id);


--
-- Name: MathModelCoefficientValue MathModel; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."MathModelCoefficientValue"
    ADD CONSTRAINT "MathModel" FOREIGN KEY (id_model) REFERENCES public."MathModel"(id);


--
-- Name: ExtruderType MathModel; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."ExtruderType"
    ADD CONSTRAINT "MathModel" FOREIGN KEY (id_model) REFERENCES public."MathModel"(id);


--
-- Name: PolymerParametrValue Parametr; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."PolymerParametrValue"
    ADD CONSTRAINT "Parametr" FOREIGN KEY (id_parametr) REFERENCES public."PolymerParametr"(id);


--
-- Name: ScrewParametrValue Parametr; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."ScrewParametrValue"
    ADD CONSTRAINT "Parametr" FOREIGN KEY (id_parametr) REFERENCES public."ScrewParametr"(id);


--
-- Name: ScrewElementParametrValue Parametr; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."ScrewElementParametrValue"
    ADD CONSTRAINT "Parametr" FOREIGN KEY (id_parametr) REFERENCES public."ScrewElementParametr"(id);


--
-- Name: ProcessParametrValue Parametr; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."ProcessParametrValue"
    ADD CONSTRAINT "Parametr" FOREIGN KEY (id_parametr) REFERENCES public."ProcessParametr"(id);


--
-- Name: MathModelCoefficientValue Parametr; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."MathModelCoefficientValue"
    ADD CONSTRAINT "Parametr" FOREIGN KEY (id_coefficient) REFERENCES public."MathModelCoefficient"(id);


--
-- Name: DieElementParametrValue Parametr; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."DieElementParametrValue"
    ADD CONSTRAINT "Parametr" FOREIGN KEY (id_parametr) REFERENCES public."DieElementParametr"(id);


--
-- Name: BarrelParametrValue Parametr; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."BarrelParametrValue"
    ADD CONSTRAINT "Parametr" FOREIGN KEY (id_parametr) REFERENCES public."BarrelParametr"(id);


--
-- Name: BarrelSectionParametrValue Parametr; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."BarrelSectionParametrValue"
    ADD CONSTRAINT "Parametr" FOREIGN KEY (id_parametr) REFERENCES public."BarrelSectionParametr"(id);


--
-- Name: PolymerParametrValue Polymer; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."PolymerParametrValue"
    ADD CONSTRAINT "Polymer" FOREIGN KEY (id_polymer) REFERENCES public."Polymer"(id);


--
-- Name: Film Polymer; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."Film"
    ADD CONSTRAINT "Polymer" FOREIGN KEY (id_polymer) REFERENCES public."Polymer"(id);


--
-- Name: MathModelCoefficientValue Polymer; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."MathModelCoefficientValue"
    ADD CONSTRAINT "Polymer" FOREIGN KEY (id_polymer) REFERENCES public."Polymer"(id);


--
-- Name: Extruder ScreConfiguration; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."Extruder"
    ADD CONSTRAINT "ScreConfiguration" FOREIGN KEY (id_screw1) REFERENCES public."ScrewPossibleСonfiguration"(id);


--
-- Name: ScrewPossibleСonfiguration Screw; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."ScrewPossibleСonfiguration"
    ADD CONSTRAINT "Screw" FOREIGN KEY (id_screw) REFERENCES public."Screw"(id);


--
-- Name: ScrewParametrValue Screw; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."ScrewParametrValue"
    ADD CONSTRAINT "Screw" FOREIGN KEY (id_screw) REFERENCES public."Screw"(id);


--
-- Name: Extruder ScrewConfiguration; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."Extruder"
    ADD CONSTRAINT "ScrewConfiguration" FOREIGN KEY (id_screw2) REFERENCES public."ScrewPossibleСonfiguration"(id);


--
-- Name: BarrelSectionInСonfiguration Section; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."BarrelSectionInСonfiguration"
    ADD CONSTRAINT "Section" FOREIGN KEY (id_element) REFERENCES public."BarrelSection"(id);


--
-- Name: BarrelSectionParametrValue Section; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."BarrelSectionParametrValue"
    ADD CONSTRAINT "Section" FOREIGN KEY (id_element) REFERENCES public."BarrelSection"(id);


--
-- Name: Extruder Type; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."Extruder"
    ADD CONSTRAINT "Type" FOREIGN KEY (id_type) REFERENCES public."ExtruderType"(id);


--
-- Name: ScrewElementParametr Unit; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."ScrewElementParametr"
    ADD CONSTRAINT "Unit" FOREIGN KEY (id_unit) REFERENCES public."Unit"(id);


--
-- Name: ScrewParametr Unit; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."ScrewParametr"
    ADD CONSTRAINT "Unit" FOREIGN KEY (id_unit) REFERENCES public."Unit"(id);


--
-- Name: PolymerParametr Unit; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."PolymerParametr"
    ADD CONSTRAINT "Unit" FOREIGN KEY (id_unit) REFERENCES public."Unit"(id);


--
-- Name: ProcessParametr Unit; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."ProcessParametr"
    ADD CONSTRAINT "Unit" FOREIGN KEY (id_unit) REFERENCES public."Unit"(id);


--
-- Name: MathModelCoefficient Unit; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."MathModelCoefficient"
    ADD CONSTRAINT "Unit" FOREIGN KEY (id_unit) REFERENCES public."Unit"(id);


--
-- Name: DieElementParametr Unit; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."DieElementParametr"
    ADD CONSTRAINT "Unit" FOREIGN KEY (id_unit) REFERENCES public."Unit"(id);


--
-- Name: BarrelParametr Unit; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."BarrelParametr"
    ADD CONSTRAINT "Unit" FOREIGN KEY (id_unit) REFERENCES public."Unit"(id);


--
-- Name: BarrelSectionParametr Unit; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."BarrelSectionParametr"
    ADD CONSTRAINT "Unit" FOREIGN KEY (id_unit) REFERENCES public."Unit"(id);


--
-- Name: ScrewElementInСonfiguration Сonfiguration; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."ScrewElementInСonfiguration"
    ADD CONSTRAINT "Сonfiguration" FOREIGN KEY (id_configuration) REFERENCES public."ScrewСonfiguration"(id);


--
-- Name: ScrewPossibleСonfiguration Сonfiguration; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."ScrewPossibleСonfiguration"
    ADD CONSTRAINT "Сonfiguration" FOREIGN KEY (id_configuration) REFERENCES public."ScrewСonfiguration"(id);


--
-- Name: BarrelSectionInСonfiguration Сonfiguration; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public."BarrelSectionInСonfiguration"
    ADD CONSTRAINT "Сonfiguration" FOREIGN KEY (id_configuration) REFERENCES public."BarrelСonfiguration"(id);


--
-- Name: SCHEMA public; Type: ACL; Schema: -; Owner: pg_database_owner
--

REVOKE USAGE ON SCHEMA public FROM PUBLIC;


--
-- PostgreSQL database dump complete
--

