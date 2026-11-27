--
-- PostgreSQL database dump
--

\restrict B8rIwi2MwlExwwgsBM6UtpzSTxT4BBhZBZtXLeUoczBEOgGqScmc9om9grKQDT9

-- Dumped from database version 18.4
-- Dumped by pg_dump version 18.4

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

--
-- Name: public; Type: SCHEMA; Schema: -; Owner: -
--

CREATE SCHEMA public;


--
-- Name: SCHEMA public; Type: COMMENT; Schema: -; Owner: -
--

COMMENT ON SCHEMA public IS 'standard public schema';


--
-- Name: trg_main_ctrlcurrent_notify(); Type: FUNCTION; Schema: public; Owner: -
--

CREATE FUNCTION public.trg_main_ctrlcurrent_notify() RETURNS trigger
    LANGUAGE plpgsql
    AS $$
DECLARE
    v_parent_id INT;
    payload     TEXT;
BEGIN
    -- 1. Достаём parent_id из main_nodes по ctrl_id
    SELECT n.parent_id
      INTO v_parent_id
      FROM main_nodes n
     WHERE n.id = NEW.ctrl_id
     LIMIT 1;

    -- 2. Собираем полный payload
    payload := json_build_object(
        'id',           NEW.id,
        'current_time', NEW.current_time,
        'ctrl_id',      NEW.ctrl_id,
        'parent_id',    v_parent_id,   -- NULL, если узел не найден
        'body',         NEW.body
    )::text;

    -- 3. Лимит NOTIFY — 8000 байт
    IF octet_length(payload) > 7900 THEN
        payload := json_build_object(
            'partial',      true,
            'id',           NEW.id,
            'current_time', NEW.current_time,
            'ctrl_id',      NEW.ctrl_id,
            'parent_id',    v_parent_id
        )::text;
    END IF;

    PERFORM pg_notify('main_ctrlcurrent_changes', payload);
    RETURN NEW;
END;
$$;


SET default_tablespace = '';

SET default_table_access_method = heap;

--
-- Name: main_armsoft; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.main_armsoft (
    id integer NOT NULL,
    name character varying(255) NOT NULL
);


--
-- Name: main_armsoft_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public.main_armsoft_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- Name: main_armsoft_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.main_armsoft_id_seq OWNED BY public.main_armsoft.id;


--
-- Name: main_ctrlcurrent; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.main_ctrlcurrent (
    id integer NOT NULL,
    "current_time" timestamp without time zone NOT NULL,
    body text NOT NULL,
    ctrl_id integer NOT NULL
);


--
-- Name: main_ctrlcurrent_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public.main_ctrlcurrent_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- Name: main_ctrlcurrent_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.main_ctrlcurrent_id_seq OWNED BY public.main_ctrlcurrent.id;


--
-- Name: main_ctrldata; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.main_ctrldata (
    id integer NOT NULL,
    "current_time" timestamp without time zone NOT NULL,
    ctrl_id integer NOT NULL,
    apn text,
    "user" text,
    pass text,
    dt integer,
    debounce integer,
    debug integer,
    est integer,
    ip text,
    tcp integer,
    tsend integer,
    ain integer,
    din integer,
    dout integer,
    door integer,
    latit text,
    longit text,
    tz integer,
    cdin integer,
    cdout integer,
    cain text,
    srise integer,
    sset integer,
    sim integer,
    gsm integer,
    gprs integer,
    signal integer,
    dbz integer,
    ipown text,
    sched text,
    ras integer,
    ver text,
    serial text,
    num integer,
    svers text,
    techn text,
    fmw integer,
    tmset text,
    ipp text,
    prep integer,
    imei bigint,
    logslvl character varying(255),
    brg integer,
    corv text,
    trafc integer,
    device_type integer
);


--
-- Name: main_ctrldata_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public.main_ctrldata_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- Name: main_ctrldata_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.main_ctrldata_id_seq OWNED BY public.main_ctrldata.id;


--
-- Name: main_ctrlevent; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.main_ctrlevent (
    id integer NOT NULL,
    event_time timestamp with time zone NOT NULL,
    event_type integer NOT NULL,
    event_level integer NOT NULL,
    event_value integer,
    ctrl_id integer NOT NULL,
    event_msg text,
    msg_all numeric DEFAULT 0 NOT NULL
);


--
-- Name: main_ctrlevent_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public.main_ctrlevent_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- Name: main_ctrlevent_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.main_ctrlevent_id_seq OWNED BY public.main_ctrlevent.id;


--
-- Name: main_ctrlinfo; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.main_ctrlinfo (
    id integer NOT NULL,
    ip_address character varying(255) NOT NULL,
    phone_num character varying(30) NOT NULL,
    arm_id integer NOT NULL,
    unit_type_id integer NOT NULL,
    meters character varying,
    rs_stat integer DEFAULT 1 NOT NULL
);


--
-- Name: COLUMN main_ctrlinfo.rs_stat; Type: COMMENT; Schema: public; Owner: -
--

COMMENT ON COLUMN public.main_ctrlinfo.rs_stat IS 'активность статистики по rs ';


--
-- Name: main_ctrlinfo_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public.main_ctrlinfo_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- Name: main_ctrlinfo_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.main_ctrlinfo_id_seq OWNED BY public.main_ctrlinfo.id;


--
-- Name: main_logs; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.main_logs (
    id integer NOT NULL,
    "current_time" timestamp without time zone NOT NULL,
    id_user integer NOT NULL,
    usr_name text NOT NULL,
    message text NOT NULL,
    log_event integer NOT NULL,
    host_from text NOT NULL,
    ctrl_id integer DEFAULT '-1'::integer NOT NULL
);


--
-- Name: main_logs_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public.main_logs_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- Name: main_logs_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.main_logs_id_seq OWNED BY public.main_logs.id;


--
-- Name: main_nodekind; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.main_nodekind (
    id integer NOT NULL,
    name character varying(255)
);


--
-- Name: main_nodekind_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public.main_nodekind_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- Name: main_nodekind_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.main_nodekind_id_seq OWNED BY public.main_nodekind.id;


--
-- Name: main_nodes; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.main_nodes (
    id integer NOT NULL,
    name character varying(255) NOT NULL,
    code character varying(255),
    node_kind_id integer NOT NULL,
    parent_id integer,
    active integer,
    light integer,
    comments character varying,
    longit real,
    letit real
);


--
-- Name: COLUMN main_nodes.longit; Type: COMMENT; Schema: public; Owner: -
--

COMMENT ON COLUMN public.main_nodes.longit IS 'широта';


--
-- Name: COLUMN main_nodes.letit; Type: COMMENT; Schema: public; Owner: -
--

COMMENT ON COLUMN public.main_nodes.letit IS 'долгота';


--
-- Name: main_nodes_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public.main_nodes_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- Name: main_nodes_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.main_nodes_id_seq OWNED BY public.main_nodes.id;


--
-- Name: main_stat; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.main_stat (
    id integer NOT NULL,
    "current_time" timestamp without time zone NOT NULL,
    "all" integer NOT NULL,
    allrvp integer NOT NULL,
    allulc integer NOT NULL,
    neterrorall integer NOT NULL,
    all_rs_errorrs integer NOT NULL,
    allerrorgsm integer NOT NULL,
    neterrorulc integer NOT NULL,
    ulc_rs_errorrs integer NOT NULL,
    ulcerrorgsm integer NOT NULL,
    neterrorrvp integer NOT NULL,
    rvp_rs_errorrs integer NOT NULL,
    rvperrorgsm integer NOT NULL
);


--
-- Name: main_stat_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public.main_stat_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- Name: main_stat_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.main_stat_id_seq OWNED BY public.main_stat.id;


--
-- Name: main_unittypes; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.main_unittypes (
    id integer NOT NULL,
    name character varying(255) NOT NULL
);


--
-- Name: main_unittypes_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public.main_unittypes_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- Name: main_unittypes_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.main_unittypes_id_seq OWNED BY public.main_unittypes.id;


--
-- Name: main_user; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.main_user (
    id integer NOT NULL,
    usr character varying(255) NOT NULL,
    pwd character varying(255) NOT NULL,
    items character varying(255) NOT NULL,
    comment character varying,
    level integer NOT NULL
);


--
-- Name: main_user_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public.main_user_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- Name: main_user_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.main_user_id_seq OWNED BY public.main_user.id;


--
-- Name: meter_info; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.meter_info (
    id integer NOT NULL,
    ctrl_id integer NOT NULL,
    parent_id integer NOT NULL,
    ip text,
    meter_type text,
    meter_factory text,
    active integer DEFAULT 1 NOT NULL
);


--
-- Name: COLUMN meter_info.active; Type: COMMENT; Schema: public; Owner: -
--

COMMENT ON COLUMN public.meter_info.active IS 'активность счетчика';


--
-- Name: meter_info_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public.meter_info_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- Name: meter_info_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.meter_info_id_seq OWNED BY public.meter_info.id;


--
-- Name: meter_value; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.meter_value (
    id integer NOT NULL,
    ctrl_id integer NOT NULL,
    date_time timestamp without time zone NOT NULL,
    ip text,
    meter_type text,
    meter_factory text,
    value double precision NOT NULL,
    is_true boolean NOT NULL,
    value_month double precision DEFAULT 0
);


--
-- Name: meter_value_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public.meter_value_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- Name: meter_value_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.meter_value_id_seq OWNED BY public.meter_value.id;


--
-- Name: main_armsoft id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.main_armsoft ALTER COLUMN id SET DEFAULT nextval('public.main_armsoft_id_seq'::regclass);


--
-- Name: main_ctrlcurrent id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.main_ctrlcurrent ALTER COLUMN id SET DEFAULT nextval('public.main_ctrlcurrent_id_seq'::regclass);


--
-- Name: main_ctrldata id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.main_ctrldata ALTER COLUMN id SET DEFAULT nextval('public.main_ctrldata_id_seq'::regclass);


--
-- Name: main_ctrlevent id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.main_ctrlevent ALTER COLUMN id SET DEFAULT nextval('public.main_ctrlevent_id_seq'::regclass);


--
-- Name: main_ctrlinfo id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.main_ctrlinfo ALTER COLUMN id SET DEFAULT nextval('public.main_ctrlinfo_id_seq'::regclass);


--
-- Name: main_logs id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.main_logs ALTER COLUMN id SET DEFAULT nextval('public.main_logs_id_seq'::regclass);


--
-- Name: main_nodekind id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.main_nodekind ALTER COLUMN id SET DEFAULT nextval('public.main_nodekind_id_seq'::regclass);


--
-- Name: main_nodes id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.main_nodes ALTER COLUMN id SET DEFAULT nextval('public.main_nodes_id_seq'::regclass);


--
-- Name: main_stat id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.main_stat ALTER COLUMN id SET DEFAULT nextval('public.main_stat_id_seq'::regclass);


--
-- Name: main_unittypes id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.main_unittypes ALTER COLUMN id SET DEFAULT nextval('public.main_unittypes_id_seq'::regclass);


--
-- Name: main_user id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.main_user ALTER COLUMN id SET DEFAULT nextval('public.main_user_id_seq'::regclass);


--
-- Name: meter_info id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.meter_info ALTER COLUMN id SET DEFAULT nextval('public.meter_info_id_seq'::regclass);


--
-- Name: meter_value id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.meter_value ALTER COLUMN id SET DEFAULT nextval('public.meter_value_id_seq'::regclass);


--
-- Name: main_armsoft main_armsoft_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.main_armsoft
    ADD CONSTRAINT main_armsoft_pkey PRIMARY KEY (id);


--
-- Name: main_ctrlcurrent main_ctrlcurrent_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.main_ctrlcurrent
    ADD CONSTRAINT main_ctrlcurrent_pkey PRIMARY KEY (id);


--
-- Name: main_ctrldata main_ctrldata_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.main_ctrldata
    ADD CONSTRAINT main_ctrldata_pkey PRIMARY KEY (id);


--
-- Name: main_ctrlinfo main_ctrlinfo_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.main_ctrlinfo
    ADD CONSTRAINT main_ctrlinfo_pkey PRIMARY KEY (id);


--
-- Name: main_logs main_logs_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.main_logs
    ADD CONSTRAINT main_logs_pkey PRIMARY KEY (id);


--
-- Name: main_nodekind main_nodekind_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.main_nodekind
    ADD CONSTRAINT main_nodekind_pkey PRIMARY KEY (id);


--
-- Name: main_nodes main_nodes_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.main_nodes
    ADD CONSTRAINT main_nodes_pkey PRIMARY KEY (id);


--
-- Name: main_unittypes main_unittypes_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.main_unittypes
    ADD CONSTRAINT main_unittypes_pkey PRIMARY KEY (id);


--
-- Name: meter_info meter_info_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.meter_info
    ADD CONSTRAINT meter_info_pkey PRIMARY KEY (id);


--
-- Name: meter_value meter_value_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.meter_value
    ADD CONSTRAINT meter_value_pkey PRIMARY KEY (id);


--
-- Name: idx_ctrlcurrent_ctrl_time; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX idx_ctrlcurrent_ctrl_time ON public.main_ctrlcurrent USING btree (ctrl_id, "current_time" DESC);


--
-- Name: idx_main_nodes_kind_active; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX idx_main_nodes_kind_active ON public.main_nodes USING btree (node_kind_id) WHERE (active = 1);


--
-- Name: idx_meter_info_ctrl_id; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX idx_meter_info_ctrl_id ON public.meter_info USING btree (ctrl_id);


--
-- Name: idx_meter_value_ctrl_dt; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX idx_meter_value_ctrl_dt ON public.meter_value USING btree (ctrl_id, date_time DESC, id DESC);


--
-- Name: idx_meter_value_ctrl_factory_dt; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX idx_meter_value_ctrl_factory_dt ON public.meter_value USING btree (ctrl_id, meter_factory, date_time DESC, id DESC);


--
-- Name: main_ctrlcurrent_ctrl_id_c4ca6f68; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX main_ctrlcurrent_ctrl_id_c4ca6f68 ON public.main_ctrlcurrent USING btree (ctrl_id);


--
-- Name: main_ctrlevent_event_time_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX main_ctrlevent_event_time_idx ON public.main_ctrlevent USING btree (event_time);


--
-- Name: main_ctrlinfo_arm_id_id_a68e8b74; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX main_ctrlinfo_arm_id_id_a68e8b74 ON public.main_ctrlinfo USING btree (arm_id);


--
-- Name: main_ctrlinfo_unit_type_id_075135a4; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX main_ctrlinfo_unit_type_id_075135a4 ON public.main_ctrlinfo USING btree (unit_type_id);


--
-- Name: main_nodes_node_kind_id_d8d2f583; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX main_nodes_node_kind_id_d8d2f583 ON public.main_nodes USING btree (node_kind_id);


--
-- Name: main_nodes_parent_id_c2a0b89d; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX main_nodes_parent_id_c2a0b89d ON public.main_nodes USING btree (parent_id);


--
-- Name: meter_value_date_time_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX meter_value_date_time_idx ON public.meter_value USING btree (date_time);


--
-- Name: main_ctrlcurrent trg_main_ctrlcurrent_after_insert; Type: TRIGGER; Schema: public; Owner: -
--

CREATE TRIGGER trg_main_ctrlcurrent_after_insert AFTER INSERT ON public.main_ctrlcurrent FOR EACH ROW EXECUTE FUNCTION public.trg_main_ctrlcurrent_notify();


--
-- Name: main_ctrlcurrent main_ctrlcurrent_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.main_ctrlcurrent
    ADD CONSTRAINT main_ctrlcurrent_fk FOREIGN KEY (ctrl_id) REFERENCES public.main_ctrlinfo(id) ON DELETE CASCADE;


--
-- Name: main_ctrldata main_ctrldata_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.main_ctrldata
    ADD CONSTRAINT main_ctrldata_fk FOREIGN KEY (ctrl_id) REFERENCES public.main_ctrlinfo(id) ON DELETE CASCADE;


--
-- Name: main_ctrlinfo main_ctrlinfo_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.main_ctrlinfo
    ADD CONSTRAINT main_ctrlinfo_fk FOREIGN KEY (id) REFERENCES public.main_nodes(id) ON DELETE CASCADE;


--
-- PostgreSQL database dump complete
--

\unrestrict B8rIwi2MwlExwwgsBM6UtpzSTxT4BBhZBZtXLeUoczBEOgGqScmc9om9grKQDT9

